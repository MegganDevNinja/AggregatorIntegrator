using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using Persistence;
using Persistence.Entities;
using PoS;
using PoS.TransactionServices;
using PoS.TransactionServices.DTO;
using TransactionServices;
using UberEats;
using UberEats.Menu;
using Utilities.Models;
using Utilities.Services;
using static Utilities.Enums;
using UberEatsStore = UberEats.Order;

namespace Utilities
{
	public class TransactionServicesMenuGenerator : TSMenuBase
	{
		private readonly UberService _uberService;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly TransactionService _service;
		private readonly ITokenService _tokenService;
		private readonly IBlobClientService _blobService;
		private readonly ITSAuthenticationService _tsAuthenticationService;
		private readonly ITSMenuBuilder _menuBuilder;
		private readonly IMenuGeneratorBuilder _menuGeneratorBuilder;
		private readonly TSSignInService _signInService;
		private readonly Repository _repository;
		private readonly IFeatureManager _featureManager;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private int menuItemId = 1;
		private bool UnconventionalMeal = false;
		private bool _noShakes;

		public TransactionServicesMenuGenerator(ILogger<TransactionServicesMenuGenerator> logger, TransactionService transactionService, UberService uberService, IOptions<MenuGenerationSettings> menuGenerationSettings, Repository repository,
			IFeatureManager featureManager, ITokenService tokenService, IBlobClientService blobClientService, TSSignInService signInService,
			ITSAuthenticationService tsAuthenticationService, ITSMenuBuilder menuBuilder, IMenuGeneratorBuilder menuGeneratorBuilder) : base(logger, transactionService, menuBuilder, menuGeneratorBuilder)
		{
			_uberService = uberService;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
			_repository = repository;
			_featureManager = featureManager;
			_tokenService = tokenService;
			_blobService = blobClientService;
			_signInService = signInService;
			_tsAuthenticationService = tsAuthenticationService;
			_menuBuilder = menuBuilder;
			_menuGeneratorBuilder = menuGeneratorBuilder;
		}

		
		public async Task<List<MenuResponseModel>> CreateUberEatsMenu()
		{
			var oheicsUberStores = await _repository.GetStores();
			var uberStores = await _uberService.GetAllStores();
			
			//Generate menu only once per menu type i.e. Classic, Halaal etc.
			var generatedMenus = new List<(UberEatsMenu, string)>();
			var cachedMenus = new ConcurrentDictionary<string, Result<ITSMenuBuilder>>();

			foreach (var detail in _menuGenerationSettings.UberEats.TSMenuDetail)
			{
				var processMenu = await ProcessMenuDetailAsync(detail, cachedMenus, generatedMenus);

				if(!processMenu.Any())
				{
					_logger.LogInformation("UberEats menu generation failed, please try again...");
					return null;
				}
			}

			var allStoresHours = await _repository.Get<StoreHours>();

			var menuResponseList = await HandleMenuUpload(oheicsUberStores, uberStores, generatedMenus.ToList(), allStoresHours.Value);
			return menuResponseList;
		}

        /// <summary>
        /// Gets a formatted TS menu for a single store by storeId and menu type.
        /// </summary>
        /// <param name="storeId">The store identifier.</param>
        /// <param name="menuType">The menu type (e.g., Classic, Halaal).</param>
        /// <returns>The formatted TSMenu, or null if retrieval/build fails.</returns>
        public async Task<TSMenu?> GetFormattedTSMenuForStoreAsync(string storeId, string menuType)
        {
            // Retrieve the TS menu builder result for the store and UberEats revenue centre
            var tsMenuResult = await GetMenuAsync(storeId, TSConstants.UberEatsRevenueCentre);
            if (tsMenuResult.IsFailure || tsMenuResult.Value is null)
            {
                _logger.LogError($"Failed to retrieve TS menu for store {storeId}.");
                return null;
            }

            // Set up menu type specifics
            IsHalaalMenu(menuType);
            var noShakes = IncludeShakes(menuType);

            // Build the TSMenu using the menu generator builder
            var tsMenu = _menuGeneratorBuilder
                .InjectPopulatedMenu(BuildMenuAsync(tsMenuResult, TSConstants.UberEatsRevenueCentre))
                .BuildMenu();

            return tsMenu;
        }




		public async Task<List<(UberEatsMenu, string)>> ProcessMenuDetailAsync(TSMenuDetail detail, ConcurrentDictionary<string, Result<ITSMenuBuilder>> cachedMenus, List<(UberEatsMenu, string)> generatedMenus)
		{
			
			if (!cachedMenus.ContainsKey(detail.StoreId))
			{
				var tsMenuResult = await GetMenuAsync(detail.StoreId, TSConstants.UberEatsRevenueCentre);

				if (tsMenuResult.IsFailure)
				{
					_logger.LogInformation("TS menu could not be retrieved, please try again...");
					return new List<(UberEatsMenu, string)>();
				}

				cachedMenus.TryAdd(detail.StoreId, tsMenuResult);
			}

			IsHalaalMenu(detail.MenuType);
			_noShakes = IncludeShakes(detail.MenuType);
			var customBuiltMenu = BuildMenuAsync(cachedMenus[detail.StoreId], TSConstants.UberEatsRevenueCentre);

			generatedMenus.Add((await PopulateUberEatsMenu(customBuiltMenu, detail.MenuType), detail.MenuType));
			return generatedMenus;
		}


		private async Task<List<MenuResponseModel>> HandleMenuUpload(List<OheicsStore> oheicsUberStores, Result<UberEatsStore.GetStoresResponse> uberStores, List<(UberEatsMenu, string)> menus, List<StoreHours> allStoresHours)
		{
			var menuResponseModelList = new List<MenuResponseModel>();
			//Use semaphore slim to not overload the uber eats endpoint with too many requests and try to optimize performance
			var semaphore = new SemaphoreSlim(10);

			//Cache menus
			var menuMappings = new Dictionary<string, UberEatsMenu>();

			foreach(var menu in menus)
			{
				menuMappings[menu.Item2] = menu.Item1;
			}

			//Loop through stores and upload menu per store
			await Task.WhenAll(uberStores.Value.stores
				.Join(
						oheicsUberStores,
						(uberStore) => uberStore.merchant_store_id.Trim(),
						(oheicsUberStore) => oheicsUberStore.BKId,
						(uberStore, oheicsUberStore) => new { uberStore, oheicsUberStore })
				.Select(async x =>
				{
					await semaphore.WaitAsync();
					
					var menuType = x.oheicsUberStore.NoShakes
					? $"{x.oheicsUberStore.MenuType}_{x.oheicsUberStore.PricingGroup}_NoShakes"
					: $"{x.oheicsUberStore.MenuType}_{x.oheicsUberStore.PricingGroup}";

					try
					{
						if (menuMappings.TryGetValue(menuType, out var selectedMenu))
						{
							selectedMenu.menus.ForEach(y => y.service_availability = GetStoreAvailibility(x.uberStore.merchant_store_id, allStoresHours));
							await UploadUberMenu(x.uberStore, selectedMenu, menuResponseModelList, menuType);
						}
					}
					finally
					{
						semaphore.Release();
					}
				}));
			return menuResponseModelList;
		}

		public async Task<List<MenuResponseModel>> UploadUberMenu(UberEatsStore.Store uberStore, UberEatsMenu menu, List<MenuResponseModel> menuResponseModels, string menuType)
		{
			try
			{
				//var jsonMenu = JsonConvert.SerializeObject(menu);
				var uploadMenu = await _uberService.UploadMenu(menu, uberStore.store_id);

				//Log to console
				var logAction = uploadMenu.IsSuccess
						? new Action<string>(message =>
						{
							menuResponseModels.Add(new MenuResponseModel
							{
								Message = $"Uber Menu for {uberStore.name}: {uberStore.merchant_store_id} has been uploaded"
							});
							_logger.LogInformation(message);
						})
						: new Action<string>(message =>
						{
							menuResponseModels.Add(
							new MenuResponseModel
							{
								Error = uploadMenu.Error
							});
							_logger.LogError(uploadMenu.Error);
						});

				logAction($"Uber Menu for {uberStore.name}: {uberStore.merchant_store_id} has been uploaded");

			}
			catch (Exception ex)
			{
				_logger.LogError(ex, $"An error occurred while processing menu for {uberStore.name} with store id: {uberStore.merchant_store_id}");
			}
			return menuResponseModels;
		}

		private List<Service_Availability> GetStoreAvailibility(string storeId, List<StoreHours> allStoresHours)
		{

			var serviceAvailability = new UberEats.Menu.Menu().service_availability;
			var storeHours = allStoresHours.FirstOrDefault(x => x.BkId == storeId.Trim());

			foreach (var storeHoursData in storeHours.StoreHoursData)
			{
				var availability = new Service_Availability
				{
					day_of_week = storeHoursData.Key.ToLower(),
					time_periods = new List<Time_Periods>
					{
						new Time_Periods { start_time = storeHoursData.Value.Split("-")[0], end_time = storeHoursData.Value.Split("-")[1] }
					}
				};

				serviceAvailability.Add(availability);
			}

			return serviceAvailability;
		}

		private async Task<UberEatsMenu> PopulateUberEatsMenu(TSMenu tsMenu, string menuType)
		{
			menuItemId = 1;
			var uberMenu = new UberEatsMenu()
			{
				display_options = new Display_Options()
				{
					disable_item_instructions = true
				}
			};

			var menu = new Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", $"{MenuName} - {menuType}" } } },
				id = "burgerKingMenu"
			};

			uberMenu.menus.Add(menu);
			var categories = new List<Category>();

			tsMenu = _menuGeneratorBuilder
				.InjectPopulatedMenu(tsMenu)
				.ConfigureShakes(_noShakes)
				.ConfigurePromos()
				.BuildMenu();

			foreach (var section in tsMenu.Sections.Where(x => !TSConstants.ExcludedSections.Any(y => x.Title.Contains(y))))
			{
				var entities = new List<UberEats.Menu.Entity>();
				bool promosActive = section.StrippedTitle == MenuSections.UpcomingPromos.Humanize() && _featureManager.IsEnabledAsync(section.StrippedTitle).Result;

				var sectionMeals = _menuGeneratorBuilder.GetSectionItems(section)
				.FormatSectionItems(section)
				.BuildItems();

				foreach (var meal in sectionMeals)
				{

					var comboMeals = meal.OfType<ComboMeals>().ToList();
					var drinks = meal.OfType<Drinks>();

					UnconventionalMeal = comboMeals?.FirstOrDefault()?.UnconventionalMeals.Any() ?? false;
					var promoType = promosActive ? GetPromoType(meal) : string.Empty;
					var promoMeal = promosActive ? GetPromoMeal(comboMeals, promoType) : null;

					var mainItem = CreateMainItem(meal.Key, comboMeals.FirstOrDefault(), promosActive, 
						drinks?.FirstOrDefault(name => name.Name.Contains(TSConstants.Medium)) ?? drinks.FirstOrDefault(), promoMeal);
					var variants = CreateMealVariants(comboMeals, mainItem, section.StrippedTitle, promosActive, drinks.ToList(), promoMeal);
					var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

					mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
					uberMenu.modifier_groups.Add(modifierGroup);
					uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

					uberMenu.items.Add(mainItem);
					uberMenu.items.AddRange(variants.Select(x => x.Item));
					uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
					entities.Add(mainItem.AsEntity());

				}

				categories.Add(new UberEats.Menu.Category
				{
					id = _uniqueNumberGenerator.Next().ToString(),
					title = new Title().CreateTitle(section.StrippedTitle),
					entities = entities
				});
			}
			menu.category_ids.AddRange(categories.Select(x => x.id));
			uberMenu.categories.AddRange(categories);

			return uberMenu;
		}

		private Meal GetPromoMeal(List<ComboMeals>? comboMeals, string promoType)
		{
			return promoType == TSConstants.MediumMeal
				? comboMeals?.FirstOrDefault()?.MediumMeal ?? new Meal()
				: promoType == TSConstants.LargeMeal
				? comboMeals?.FirstOrDefault()?.LargeMeal ?? new Meal()
				: comboMeals?.FirstOrDefault()?.ALaCarte ?? new Meal();
		}

		private string GetPromoType(IGrouping<string, MealItem> meal)
		{
			return _menuGenerationSettings.AlaCartePromo.Any(promo => RemoveMealSuffix(meal.Key).Contains(promo.Value))
				? TSConstants.Only
				: _menuGenerationSettings.LargePromo.Any(promo => RemoveMealSuffix(meal.Key).Contains(promo.Value))
				? TSConstants.LargeMeal
				: TSConstants.MediumMeal;
		}


		private Item CreateMainItem(string mealName, ComboMeals meal, bool promosActive, Drinks drink = default!, Meal promoMeal = default!)
		{
			var unconventionalMeal = meal?.UnconventionalMeals?.FirstOrDefault() ?? new ComboGroups();
			var standardMeal = meal?.MediumMeal?.ALaCarte ?? meal?.ALaCarte?.ALaCarte;

			var title = CreateMealTitle(mealName, meal, promosActive, promoMeal);

			var description = GetMainItemDescription(drink, unconventionalMeal, standardMeal, promoMeal);

			var imageUrl = GetMainItemImage(drink, unconventionalMeal, standardMeal, promoMeal);

			var externalId = GetMainItemSku(drink, unconventionalMeal, standardMeal, promoMeal);

			var price = GetMainItemPrice(meal, drink, standardMeal, promoMeal, promosActive);

			return new Item
			{
				id = !promosActive ? mealName : $"{mealName} - {TSConstants.Promo}",
				title = title,
				description = new Description().CreateDescription(description),
				image_url = imageUrl,
				external_data = externalId,
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(price)
				}
			};
		}

		private Title CreateMealTitle(string mealName, ComboMeals meal, bool promosActive, Meal promoMeal)
		{
			return !promosActive
							? new Title().CreateTitle(mealName)
							: !promosActive && meal.MediumMeal is null && !meal.UnconventionalMeals.Any()
							? new Title().CreateTitle(meal?.ALaCarte?.Name)
							: new Title().CreateTitle($"{RemoveMealSuffix(mealName)} {promoMeal.Name}");
		}

		private double GetMainItemPrice(ComboMeals? meal, Drinks? drink, ALaCarte? standardMeal, Meal promoMeal, bool promosActive)
		{
			return UnconventionalMeal
							? ComboMealMainItemPricing(meal.UnconventionalMeals)
							: drink is not null
							? drink.Prices.FirstOrDefault().PriceInRandsAndCents
							: meal.MediumMeal is not null && MainItemPricing(meal.MediumMeal) == 0 && !promosActive
							? standardMeal.Prices.FirstOrDefault().PriceInRandsAndCents
							: promosActive
							? MainItemPricing(promoMeal)
							: MainItemPricing(meal.MediumMeal ?? meal.ALaCarte);
		}

		private string GetMainItemSku(Drinks? drink, ComboGroups unconventionalMeal, ALaCarte? standardMeal, Meal promoMeal)
		{
			return UnconventionalMeal
							? unconventionalMeal.ComboMealId
							: drink is not null
							? drink.MenuItemId
							: promoMeal is not null
							? $"{promoMeal.ALaCarte?.MenuItemId} - {TSConstants.Promo}"
							: standardMeal?.MenuItemId ?? string.Empty;
		}

		private string GetMainItemImage(Drinks? drink, ComboGroups unconventionalMeal, ALaCarte? standardMeal, Meal promoMeal)
		{
			return UnconventionalMeal
							? unconventionalMeal.ImageUrl
							: drink is not null
							? drink.ImageUrl
							: promoMeal is not null
							? promoMeal.ALaCarte.ImageUrl
							: standardMeal?.ImageUrl ?? string.Empty;
		}

		private string GetMainItemDescription(Drinks? drink, ComboGroups unconventionalMeal, ALaCarte? standardMeal, Meal promoMeal)
		{
			return UnconventionalMeal
							? unconventionalMeal.Description
							: drink is not null
							? drink.Description
							: promoMeal is not null
							? promoMeal.ALaCarte.Description
							: standardMeal?.Description ?? string.Empty;
		}

		private double ComboMealMainItemPricing(List<ComboGroups> meal)
		{
			var defaultItems = meal?.Where(x => x.ComboMealItems.Any(item => item.IsDefault))
				.SelectMany(x => x.ComboMealItems.Where(item => item.IsDefault && !string.IsNullOrEmpty(item.MenuItemName)));

			var price = defaultItems?.Sum(item => item.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents);

			return price ?? 0;
		}

		public double MainItemPricing(Meal? meal)
		{

			var mainItem = meal?.ALaCarte is not null ? meal?.ALaCarte.Prices.FirstOrDefault()?.PriceInRandsAndCents : 0;
			var defaultSide = meal.Sides is not null && meal.Sides.Any() ? meal?.Sides.FirstOrDefault(side => side.IsDefault)?.Prices.FirstOrDefault()?.PriceInRandsAndCents : 0;
			var defaultDrink = meal.Drinks is not null && meal.Drinks.Any() ? meal?.Drinks.FirstOrDefault(drink => drink.IsDefault)?.Prices.FirstOrDefault()?.PriceInRandsAndCents : 0;
			double price = (double)mainItem + (double)defaultSide + (double)defaultDrink;
			
			return price;
		}


		private List<Variant> CreateMealVariants(List<ComboMeals> meals, Item mainItem, string section, bool promosActive, List<Drinks> drinks = default!, Meal promoMeal = default!)
		{
			var mealVariants = new List<Variant>();

			foreach (var meal in meals)
			{
				if (!UnconventionalMeal)
				{
					if (promosActive)
					{
						var promoItem = CreateVariant(promoMeal, mainItem, promosActive);
						mealVariants.Add(promoItem);
					}
					else
					{
						var variants = new List<Variant>
						{
							CreateVariant(meal.ALaCarte, mainItem, section: section),
							CreateVariant(meal.MediumMeal, mainItem, section: section),
							CreateVariant(meal.LargeMeal, mainItem, section: section)
						};

						mealVariants.AddRange(variants.Where(variant => variant.Item is not null));
					}
				}
				else
				{
					mealVariants = CreateUnconventionalMealVariants(mainItem, meal.UnconventionalMeals, section);
				}
			}

			if(drinks.Any())
			{
				foreach(var drink in drinks)
				{
					mealVariants.Add(CreateBeverageVariant(drink, mainItem));
				}
				
			}



			return mealVariants;
		}

		private Variant CreateVariant(Meal meal, Item mainItem, bool promosActive = false, string section = "")
		{
			if (meal is null || meal.ALaCarte is null)
				return new Variant();

			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();

			var item = new Item
			{
				id = $"{meal.ALaCarte.Name} {meal.Name}-{menuItemId++}",
				title = meal.ALaCarte.Name != meal.Name
				? new Title().CreateTitle($"{meal.ALaCarte.Name} {meal.Name}")
				: new Title().CreateTitle($"{meal.ALaCarte.Name}"),
				external_data = string.IsNullOrEmpty(meal.Id)
				? $"{meal.ALaCarte.MenuItemId} : {meal.ALaCarte?.Prices?.FirstOrDefault()?.FormattedPrice}"
				: $"{meal.Id} - {meal.ALaCarte.MenuItemId} : {meal.ALaCarte.Prices.FirstOrDefault()?.FormattedPrice}",
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(VariantPricing(meal, mainItem))
				}
			};

			var condiments = !promosActive ? 
				meal?.ALaCarte?.CondimentGroups?.Condiments ?? new List<Condiments>() 
				: meal?.ALaCarte?.CondimentGroups?.Condiments.Where(group => !group.Name.Contains("Have it your way"));

			if(condiments.Any())
			{
				foreach (var condiment in condiments)
				{
					var mainItemModifiers = BurgerModifierItems(condiment, meal?.Name, mainItem.id);
					variantModifierItems.AddRange(mainItemModifiers);
					variantModifierGroups.Add(CreateVariantModifierGroup(condiment.Name, condiment.MinimumCount, condiment.CondimentRefItems.Count(), mainItemModifiers, item.title.translations.FirstOrDefault().Value));

					if (meal.Name.Contains(TSConstants.Fries))
					{
						var condimentGroup = variantModifierGroups.LastOrDefault(x => x.title.translations.FirstOrDefault().Value == condiment?.Name);

						if (condimentGroup is not null)
						{
							item.modifier_group_ids.ids
									.Add(condimentGroup.id);
						}
					}
				}
			}
	
			if(meal.Sides is not null && meal.Sides.Any())
			{
				var sideModifierItems = SideModifierItems(meal.Sides, meal.Name, item, promosActive);
				variantModifierItems.AddRange(sideModifierItems);
				variantModifierGroups.Add(CreateVariantModifierGroup(meal.Sides?.FirstOrDefault()?.GroupName, 1, 1, sideModifierItems, meal.Name));

				var hasCondiments = meal.Sides.FirstOrDefault()?.CondimentGroups?.Condiments.Any() ?? false;

				if (hasCondiments && !promosActive)
				{
					var condimentItems = meal.Sides.FirstOrDefault()?.CondimentGroups?.Condiments.ToList();

					foreach (var condiment in condimentItems)
					{
						var sideCondiments = BurgerModifierItems(condiment, meal.Name, item.id);
						variantModifierItems.AddRange(sideCondiments);
						variantModifierGroups.Add(CreateVariantModifierGroup(condiment.Name, 0, condiment?.CondimentRefItems.Count() ?? 0, sideCondiments, meal.Name, condiment?.CondimentGroupRefId));

						var condimentGroup = variantModifierGroups.Where(x => x.title.translations.FirstOrDefault().Value ==
								(string.IsNullOrEmpty(condiment?.Name) ? "Choose Free Dips" : condiment?.Name));

						if (condimentGroup.Any())
						{
							foreach (var side in meal.Sides)
							{
								sideModifierItems.Where(x => x.title.translations.FirstOrDefault().Value == side.Name).Select(x => x.modifier_group_ids.ids).FirstOrDefault()
										.Add(condimentGroup
										.Select(x => x.id).FirstOrDefault());
							}
						}
					}
				}
			}

			if(meal.Drinks is not null && meal.Drinks.Any())
			{
				var drinkModifierItems = DrinkModifierItems(meal.Drinks, item, promosActive);
				variantModifierItems.AddRange(drinkModifierItems);
				variantModifierGroups.Add(CreateVariantModifierGroup(meal.Drinks.FirstOrDefault().GroupName ?? string.Empty, 1, 1, drinkModifierItems, meal.Name));
			}

			item.modifier_group_ids.ids.AddRange(variantModifierGroups.Where(group => !group.title.translations.FirstOrDefault().Value.Contains("sauce")).Select(x => x.id));
		
			return new Variant()
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};
		}

		private List<Variant> CreateUnconventionalMealVariants(Item mainItem, List<ComboGroups> comboGroups, string section)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();
			var variantMainItems = new List<Item>();
			var variants = new List<Variant>();
			var mainItemCheckComplete = false;
			var mainItemCount = 0;

			var item = new Item
			{
				id = $"{mainItem.title.translations.FirstOrDefault().Value} - {menuItemId++}",
				title = new Title().CreateTitle(mainItem.title.translations.FirstOrDefault().Value),
				external_data = $"{comboGroups.FirstOrDefault()?.ComboMealId} - {comboGroups?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.MenuRefId}" +
				$" : {comboGroups?.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.ComboPrices.FirstOrDefault()?.FormattedPrice}",
				price_info = new Price_Info
				{
					price = 0
				}
			};

			foreach(var comboGroup in comboGroups)
			{
				if(ShouldHaveMainItem(section, comboGroup.IsMainItem))
				{
					variantMainItems = VariantModifierItems(comboGroup, ref mainItemCheckComplete, ref mainItemCount, comboGroups.Count() == 10);
					variantModifierItems.AddRange(variantMainItems);
					variantModifierGroups.Add(CreateVariantModifierGroup(comboGroup.Name, 1, 1, variantMainItems, item.title.translations.FirstOrDefault().Value));
				}

				if(comboGroup.ComboMealItems.Any(item => item.CondimentsGroups.Condiments.Any()))
				{
					foreach (var comboMealItem in comboGroup.ComboMealItems)
					{
						foreach(var condiment in comboMealItem.CondimentsGroups.Condiments)
						{
							var mainItemModifiers = BurgerModifierItems(condiment, comboGroup.Name, mainItem.id);
							variantModifierItems.AddRange(mainItemModifiers);
							variantModifierGroups.Add(CreateVariantModifierGroup(condiment.Name, condiment.MinimumCount, condiment.MaximumCount, mainItemModifiers, item.title.translations.FirstOrDefault().Value));

                            var isSideCondiments = comboGroup.Name.Contains(TSConstants.Sides) || comboGroup.Name.Contains(TSConstants.Fries);
                            //var predicate = filterByCondiment(isSideCondiments, condiment.Name);
                            var condimentGroup = variantModifierGroups.Where(group => group.title.translations.FirstOrDefault().Value == condiment.Name);
							if (condimentGroup.Any() && (comboGroups.Count == 10 || comboGroup.Name.Contains("Fries Small") || comboGroup.Name.Contains("Sides King Jr")))
							{
								variantMainItems.Where(x => comboMealItem.MenuItemName == x.title.translations.FirstOrDefault().Value).Select(x => x.modifier_group_ids.ids).FirstOrDefault()
											.Add(condimentGroup
											.Select(x => x.id).FirstOrDefault());
							}
						}
					}
				}
			}

			if (comboGroups.Count() == 10)
			{
				item.modifier_group_ids.ids.AddRange(variantModifierGroups.Where(x => x.modifier_options.Count() <= 9 && x.quantity_info.quantity.max_permitted == 1).Select(x => x.id));
			}
			else
			{
				item.modifier_group_ids.ids.AddRange(variantModifierGroups.Where(group => !group.title.translations.FirstOrDefault().Value.Contains("sauce")).Select(x => x.id));
			}

			var variant = new Variant
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};
			variants.Add(variant);
			return variants;
		}

		private Func<Modifier_Groups, bool> filterByCondiment(bool isSideCondiments, string condimentName)
		{
			return group =>
				isSideCondiments
					? group.title.translations.FirstOrDefault().Value == "Would you like to add another sauce"
					: group.title.translations.FirstOrDefault().Value == condimentName;
		}

		private bool ShouldHaveMainItem(string section, bool isMainItem)
		{
			if ((section == MenuSections.KidsJuniorMeals.Humanize() || section == MenuSections.KingValueMeals.Humanize()) && isMainItem)
				return false;
			else return true;
		}

		private List<Sides> GetSideItems(List<Sides> sides, bool isPromo)
		{
			return isPromo
			? sides.Where(side => side.IsDefault).ToList()
			: sides;
		}

		private List<Drinks> GetDrinkItems(List<Drinks> drinks, bool isPromo)
		{
			return isPromo
				? drinks.Where(drink => drink.IsDefault).ToList()
				: drinks;
		}

		public double VariantPricing(Meal product, Item mainMeal = default!)
		{
			double price = 0;
			var mainItem = product.ALaCarte.Prices.Any() ? Math.Truncate(product.ALaCarte.Prices.FirstOrDefault().PriceInRandsAndCents) : 0;
			
			if (product.Name.Contains("Only"))
			{
				price = mainMeal is not null ? mainItem - mainMeal.price_info.price : mainItem;
			}
			else
			{
				var defaultSide = product.Sides is not null
					? product.Sides.Where(x => x.IsDefault).Select(x => x.Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault()).FirstOrDefault()
					: 0;
				var defaultDrink = product.Drinks is not null
					? product.Drinks.Where(x => x.IsDefault).Select(x => x.Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault()).FirstOrDefault()
					: 0;

				price = mainMeal is not null ? (mainItem + defaultSide + defaultDrink) - mainMeal.price_info.price
					: mainItem + defaultSide + defaultDrink;
			}
			return Math.Round(price, 0, MidpointRounding.AwayFromZero);
		}

		private List<Item> BurgerModifierItems(Condiments condiments, string mealName, string mainItemId)
		{
			var variantModifierItems = new List<Item>();

			if (condiments.CondimentRefItems.Any())
			{
				foreach (var item in condiments.CondimentRefItems)
				{
					var price = item.Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();

					var id = $"{mainItemId} - {mealName} - {menuItemId++}";
					variantModifierItems.Add(new Item
					{
						id = id.Length < 255 ? id : id.Substring(0, 255),
						title = new Title().CreateTitle(item.Name),
						external_data = $"{item.CondimentId} - {Constants.Condiment} : {item.Prices.FirstOrDefault().FormattedPrice}",
						price_info = new Price_Info
						{
							price = (int)Math.Round(price)
						}
					});

				}
			}
			return variantModifierItems;
		}

		private List<Item> SideModifierItems(List<Sides> sideItems, string mealName, Item mainItem, bool isPromo)
		{
			var variantModifierItems = new List<Item>();
			var sides = GetSideItems(sideItems, isPromo);

			foreach (var side in sides)
			{
				var defaultPrice = sides.Where(x => x.IsDefault).FirstOrDefault().Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();
				var price = side.Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();

				var id = $"{mainItem.id} - {mealName} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(side.Name),
					external_data = $"{side.MenuItemId} : {side.Prices.FirstOrDefault().FormattedPrice}",
					price_info = new Price_Info
					{
						price = (int)Math.Round(price - defaultPrice)
					},
				});
			}
			return variantModifierItems;
		}

		private List<Item> DrinkModifierItems(List<Drinks> drinkItems, Item mainItem, bool isPromo)
		{
			var variantModifierItems = new List<Item>();
			var drinks = GetDrinkItems(drinkItems, isPromo);

			foreach (var drink in drinks.Where(drink => !drink.DrinkTags.Any(tag => tag.Contains("Hot Beverages"))))
			{
				var defaultPrice = drinks.Where(x => x.IsDefault).FirstOrDefault().Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();
				var price = drink.Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();

				var id = $"{mainItem.id} - {drink.MenuItemId} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(drink.Name ?? "Drink") ?? new Title().CreateTitle("Drink"),
					external_data = $"{drink.MenuItemId} : {drink.Prices.FirstOrDefault().FormattedPrice}",
					price_info = new Price_Info
					{
						price = drink.Name.Contains("Water") ? 0 : (int)Math.Round(price - defaultPrice)
					}
				});
			}
			return variantModifierItems;
		}


        private Modifier_Groups CreateVariantModifierGroup(string groupName, int condimentItemsMin, int condimentItemsMax, List<Item> variantModifierItems, string productTitle, int? condimentGroupId = 0)
        {
            var id = $"{(condimentGroupId == 0 ? productTitle : condimentGroupId)} - {groupName} - {menuItemId++}";
            return new Modifier_Groups()
            {
                id = id.Length < 255 ? id : id.Substring(0, 255),
                title = !string.IsNullOrEmpty(groupName)
				? new Title { translations = new Dictionary<string, string>() { { "Title", $"{groupName}" } } }
				: new Title { translations = new Dictionary<string, string>() { { "Title", "Choose Free Dips" } } },
				quantity_info = new Quantity_Info1()
                {
                    quantity = new Quantity1()
                    {
                        min_permitted = condimentItemsMin,
                        max_permitted = condimentItemsMax
                    }
                },
                modifier_options = variantModifierItems.AsModifierOptions().ToList()
            };
        }

		private Modifier_Groups ModifierGroup(IEnumerable<Item> variants) => new Modifier_Groups()
		{
			id = _uniqueNumberGenerator.Next().ToString(),
			title = new Title().CreateTitle("Select"),
			quantity_info = new Quantity_Info1()
			{
				quantity = new Quantity1()
				{
					min_permitted = 1,
					max_permitted = 1,
				}
			},
			modifier_options = variants.AsModifierOptions().ToList(),
		};

		


		private IEnumerable<Variant> CreateBeverageVariants(IGrouping<string, Drinks> beverages, Item mainMenuItem)
		{
			var variants = new List<Variant>();
			foreach (var variant in beverages)
			{
				variants.Add(CreateBeverageVariant(variant, mainMenuItem));
				if (variants is null)
					continue;

			}

			return variants;
		}

		private Variant CreateBeverageVariant(Drinks beverage, Item mainMenuItem)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();
			var item = new Item()
			{
				id = $"{beverage.Name} - {menuItemId++}",
				title = new Title().CreateTitle(beverage.Name ?? "Beverage") ?? new Title().CreateTitle("Beverage"),
				external_data = $"{beverage.MenuItemId} : {beverage.Prices.FirstOrDefault()?.FormattedPrice}",
				price_info = new Price_Info
				{
					price = beverage.Prices.Any()
					? (int)Math.Truncate(beverage.Prices.FirstOrDefault().PriceInRandsAndCents - mainMenuItem.price_info.price)
					: 0
				}
			};

			return new Variant()
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};
		}

		private List<Item> VariantModifierItems(ComboGroups variantGroup, ref bool mainItemCheckComplete, ref int mainItemCount, bool isFamilyMeal = false)
		{
			var variantModifierItems = new List<Item>();

			var defaultPrice = variantGroup.ComboMealItems.Where(x => x.IsDefault).SelectMany(x => x.ComboPrices.Select(x => x.PriceInRandsAndCents)).Sum();

			foreach (var item in variantGroup.ComboMealItems)
			{
				if (string.IsNullOrEmpty(item.MenuItemName))
					continue;
				var price = item.ComboPrices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();
				var id = $"{variantGroup.Name} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(item.MenuItemName ?? "Item") ?? new Title().CreateTitle("Item"),
					external_data = isFamilyMeal && IsMainItem(ref mainItemCheckComplete, ref mainItemCount, variantGroup) 
					? $"{item.MenuRefId}{Constants.MainItemIdentifier} : {item.ComboPrices.FirstOrDefault()?.FormattedPrice}" 
					: $"{item.MenuRefId} : {item.ComboPrices.FirstOrDefault()?.FormattedPrice}",
					price_info = new Price_Info
					{
						price = item.IsDefault || price - defaultPrice < 0 && item.MenuItemName != "No Toy"
						? 0
						: (int)Math.Round(price - defaultPrice)
					}
				});
				
			}
			return variantModifierItems;
		}

		private bool IsMainItem(ref bool mainItemCheckComplete, ref int mainItemCount, ComboGroups variantGroup)
		{
			if (mainItemCheckComplete)
				return false;

			if (variantGroup.IsMainGroup)
			{
				mainItemCount++;

				if(mainItemCount == variantGroup.ComboMealItems.Count())
				{
					mainItemCheckComplete = true;
				}
				return true;
			}

			return false;
		}
	}
}
