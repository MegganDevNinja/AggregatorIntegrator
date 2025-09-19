using System.Collections.Concurrent;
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
		private readonly TSSignInService _signInService;
		private readonly Repository _repository;
		private readonly IFeatureManager _featureManager;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private int menuItemId = 1;
		private bool _noShakes;
		private bool _halaal;
		private bool _petBottle;

		private List<string> sideGroups = new List<string>
		{
			"Crispy Chicken Wings",
			"Chicken Wings",
			"Nuggets",
			"Chicken Tenders",
			"Onion Rings",
			"Chilli Cheese Bites",
			"Crispy Dunked Wings",
			"Dunked Wings",
			"Nacho Cheese Loaded Fries",
			"Bacon Loaded Fries",
			"Fries"
		};

		public TransactionServicesMenuGenerator(ILogger<TransactionServicesMenuGenerator> logger, TransactionService transactionService, UberService uberService, IOptions<MenuGenerationSettings> menuGenerationSettings, Repository repository,
			IFeatureManager featureManager, ITokenService tokenService, IBlobClientService blobClientService, TSSignInService signInService,
			ITSAuthenticationService tsAuthenticationService) : base(logger, transactionService)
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
		}

		
		public async Task<List<MenuResponseModel>> CreateUberEatsMenu()
		{
			var oheicsUberStores = await _repository.GetStores();
			var uberStores = await _uberService.GetAllStores();
			
			//Generate menu only once per menu type i.e. Classic, Halaal etc.
			var generatedMenus = new List<(UberEatsMenu, string)>();
			var cachedMenus = new ConcurrentDictionary<string, TSMenu>();
			var menuType = string.Empty;

			foreach (var detail in _menuGenerationSettings.UberEats.TSMenuDetail)
			{
				await ProcessMenuDetailAsync(detail, cachedMenus, generatedMenus);
			}

			var allStoresHours = await _repository.Get<StoreHours>();

			var menuResponseList = await HandleMenuUpload(oheicsUberStores, uberStores, generatedMenus.ToList(), allStoresHours.Value);
			return menuResponseList;
		}

		public async Task<List<(UberEatsMenu, string)>> ProcessMenuDetailAsync(TSMenuDetail detail, ConcurrentDictionary<string, TSMenu> cachedMenus, List<(UberEatsMenu, string)> generatedMenus)
		{
			if (!cachedMenus.ContainsKey(detail.StoreId))
			{
				var tsMenu = await GetTransactionServicesMenu(detail.StoreId, TSConstants.UberEatsRevenueCentre);

				if (tsMenu.IsFailure)
				{
					_logger.LogError($"Failed to retrieve menu for store {detail.StoreId}: {tsMenu.Error}");
					return new List<(UberEatsMenu, string)> { };
				}

				cachedMenus.TryAdd(detail.StoreId, tsMenu.Value);
			}

			_noShakes = detail.MenuType.Contains("NoShakes");
			_halaal = detail.MenuType.Contains("Halaal");
			_petBottle = detail.MenuType.Contains("PET");

			generatedMenus.Add((await PopulateUberEatsMenu(cachedMenus[detail.StoreId], detail.MenuType), detail.MenuType));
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

					var menuType = new List<string> { x.oheicsUberStore.MenuType };

					if (x.oheicsUberStore.PET)
						menuType.Add("PET");

					if (x.oheicsUberStore.NoShakes)
						menuType.Add("NoShakes");

					var menuName = string.Join("_", menuType);

					try
					{
						if (menuMappings.TryGetValue(menuName, out var selectedMenu))
						{
							selectedMenu.menus.ForEach(y => y.service_availability = GetStoreAvailibility(x.uberStore.merchant_store_id, allStoresHours));
							await UploadUberMenu(x.uberStore, selectedMenu, menuResponseModelList, menuName);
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
								Message = $"Uber Menu {menuType} for {uberStore.name}: {uberStore.merchant_store_id} has been uploaded"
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

				logAction($"Uber Menu {menuType} for {uberStore.name}: {uberStore.merchant_store_id} has been uploaded");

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

			if (_noShakes)
			{
				var shakesSection = tsMenu.Sections.Where(x => x.Title == MenuSections.Shakes.Humanize());
				if (shakesSection.Any())
				{
					tsMenu.Sections.RemoveAll(x => x.Title == MenuSections.Shakes.Humanize());
				}
			}
			else
			{
				tsMenu.Sections.Add(new Section
				{
					Title = "Shakes",
					SectionItems = tsMenu.Sections.Where(section => section.StrippedTitle == "Beverages").SelectMany(x => x.SectionItems.Where(item => item.ItemName.Contains("Shake") || item.ItemName.Contains("Milkshake"))).ToList()
				});
			}

			var promo = _menuGenerationSettings.SectionMappings
							.FirstOrDefault(x => x.Title == MenuSections.UpcomingPromos.Humanize());

			if(promo.Items.Any() && promo.Items is not null)
			{
				var promoItemsMeals = tsMenu.Sections.SelectMany(section => section.SectionItems.Where(sectionItem => promo.Items.Any(item =>
											string.Equals(item, sectionItem.ItemName.Replace("Meal", "").Trim(), StringComparison.OrdinalIgnoreCase))));

				var existingPromoSection = tsMenu.Sections.Where(x => x.Title == Constants.UpcomingPromos);
				if (!existingPromoSection.Any())
				{
					tsMenu.Sections.Add(new Section
					{
						Title = Constants.UpcomingPromos,
						SectionItems = promoItemsMeals.Distinct().ToList()
					});
				}
			}

			foreach (var section in tsMenu.Sections.Where(x => !TSConstants.ExcludedSections.Any(y => x.Title.Contains(y))))
			{
				var entities = new List<UberEats.Menu.Entity>();
				var sectionTitle = section.StrippedTitle.DehumanizeTo<MenuSections>();
				bool isKidsJrMeals = sectionTitle == MenuSections.KidsJuniorMeals;
				bool isFamilyMeals = sectionTitle == MenuSections.FamilyMeals;
				bool isKingBoxMeals = sectionTitle == MenuSections.Favourites || sectionTitle == MenuSections.ChickenBurgers;
				bool isKingValueMeals = sectionTitle == MenuSections.KingValueMeals;

				ILookup<string, List<ComboGroups>> comboMeals;
				ILookup<string, Meal> standardMeals;
				IEnumerable<IGrouping<string, Drinks>> beverages;
				GetSectionItems(tsMenu, section, sectionTitle, out comboMeals, out standardMeals, out beverages);

				foreach (var meal in standardMeals)
				{
					if (section.StrippedTitle == Constants.UpcomingPromos)
					{
						if (await _featureManager.IsEnabledAsync(Constants.UpcomingPromos))
						{
							var alaCarteProduct = _menuGenerationSettings.AlaCartePromo?.Any(x => meal.Key.ToLower().Replace("meal", "").Trim().Equals(x.Key.ToLower()) && x.Value == true
							|| meal.Any(y => $"{y.ALaCarte.Name} {y.Name}" == x.Key)) == true;
							var largeMeal = _menuGenerationSettings.LargePromo?.Any(x => meal.Key.ToLower().Contains(x.Key.ToLower()) && x.Value) == true;
							var product = alaCarteProduct
												? meal.FirstOrDefault(x => !x.Name.Contains(Constants.Medium) && !x.Name.Contains(Constants.Large))
												: largeMeal
												? meal.FirstOrDefault(x => x.Name.Contains(Constants.Large))
												: meal.FirstOrDefault(x => x.Name.Contains(Constants.Medium));

							product.IsPromo = true;
							product.IsPromoPricing = alaCarteProduct;
							product.IsLargeMealPromoPricing = largeMeal;

							var promoItem = new Item
							{
								id = $"{product.ALaCarte.Name} {product.Name} - Promo",
								title = new Title().CreateTitle($"{product.ALaCarte.Name} {product.Name}"),
								description = new Description().CreateDescription(product.ALaCarte.Description),
								image_url = product.ALaCarte.ImageUrl,
								external_data = $"{product.ALaCarte.MenuItemId} - Promo",
								price_info = new Price_Info
								{
									price = (int)Math.Truncate(VariantPricing(product))
								}
							};

							var variant = CreateVariant(product, promoItem, section.StrippedTitle);
							product.IsPromo = false;
							var promoModifierGroup = AlacarteModifierGroup(variant);
							promoItem.modifier_group_ids.ids.Add(promoModifierGroup.id);
							uberMenu.modifier_groups.Add(promoModifierGroup);
							uberMenu.modifier_groups.AddRange(variant.ModifierGroups);
							uberMenu.items.Add(promoItem);
							uberMenu.items.Add(variant.Item);
							uberMenu.items.AddRange(variant.ModifierItems);
							entities.Add(promoItem.AsEntity());
						}
					}
					else
					{
						
						var mainItem = CreateStandardMealMainItem(meal, section.StrippedTitle);
						//Large, medium, A la carte
						var variants = CreateStandardMealVariants(meal, mainItem, section.StrippedTitle);

						//Main modifier group i.e. Select Meal Type
						var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

						mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
						uberMenu.modifier_groups.Add(modifierGroup);
						uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

						uberMenu.items.Add(mainItem);
						uberMenu.items.AddRange(variants.Select(x => x.Item));
						uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
						entities.Add(mainItem.AsEntity());
						

					}
				}

				foreach (var meal in comboMeals)
				{
					if(sectionTitle == MenuSections.KingValueMeals)
					{
						var alacarteItem = CreateKingValueMealsAlacarteItem(meal.FirstOrDefault()?.FirstOrDefault()?.ComboMealItems.FirstOrDefault());
						var alacarteVariant = CreateAlacarteVariant(meal.FirstOrDefault()?.FirstOrDefault()?.ComboMealItems.FirstOrDefault(), alacarteItem);
						var alacartemodifierGroup = AlacarteModifierGroup(alacarteVariant);
						alacarteItem.modifier_group_ids.ids.Add(alacartemodifierGroup.id);
						uberMenu.modifier_groups.Add(alacartemodifierGroup);
						uberMenu.modifier_groups.AddRange(alacarteVariant.ModifierGroups);
						uberMenu.items.Add(alacarteItem);
						uberMenu.items.Add(alacarteVariant.Item);
						uberMenu.items.AddRange(alacarteVariant.ModifierItems);
						entities.Add(alacarteItem.AsEntity());

					}

					var mainItem = CreateComboMealsMainItem(meal, isKidsJrMeals);
					var variants = CreateComboMealVariants(meal, mainItem, isKingBoxMeals, isKidsJrMeals, isFamilyMeals, isKingValueMeals);
					//var variants = CreateFamilyMealVariants(meal, mainItem);
					var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

					mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
					uberMenu.modifier_groups.Add(modifierGroup);
					uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

					uberMenu.items.Add(mainItem);
					uberMenu.items.AddRange(variants.Select(x => x.Item));
					uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
					entities.Add(mainItem.AsEntity());
				}

				foreach (var beverage in beverages)
				{

					if (section.StrippedTitle == Constants.UpcomingPromos)
					{
						if (await _featureManager.IsEnabledAsync(Constants.UpcomingPromos))
						{
							var promoDrinks = beverage.FirstOrDefault();
							promoDrinks.IsPromo = true;

							var promoItem = new Item
							{
								id = $"{promoDrinks.Name} - Promo",
								title = new Title().CreateTitle($"{promoDrinks.Name}"),
								description = new Description().CreateDescription(promoDrinks.Description),
								image_url = promoDrinks.ImageUrl,
								external_data = $"{promoDrinks.MenuItemId} - Promo",
								price_info = new Price_Info
								{
									price = (int)Math.Truncate(BeveragesMainItemPricing(beverage))
								}
							};

							uberMenu.items.Add(promoItem);
							entities.Add(promoItem.AsEntity());
						}
					}
					else
					{

						var mainItem = CreateBeveragesMainItem(beverage);
						//Large, medium, A la carte
						var variants = CreateBeverageVariants(beverage, mainItem);

						//Main modifier group i.e. Select Meal Type
						var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

						mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
						uberMenu.modifier_groups.Add(modifierGroup);
						uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

						uberMenu.items.Add(mainItem);
						uberMenu.items.AddRange(variants.Select(x => x.Item));
						uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
						entities.Add(mainItem.AsEntity());
					}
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

		private Modifier_Groups AlacarteModifierGroup(Variant variant)
		{
			return new Modifier_Groups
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
				modifier_options = new List<Modifier_Options>
								{
									new Modifier_Options
									{
										id = variant.Item.id,
										type = "ITEM"
									}
								}
			};
		}

		private void GetSectionItems(TSMenu tsMenu, Section? section, MenuSections sectionTitle, out ILookup<string, List<ComboGroups>> comboMeals, out ILookup<string, Meal> standardMeals, 
			out IEnumerable<IGrouping<string, Drinks>> beverages)
		{

			var sectionMeals = tsMenu.ComboMeals.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name));
		
			if (section.StrippedTitle == "Sides & Dips")
			{

				var outlierProducts = tsMenu.OutlierProducts.Where(x => section.SectionItems.Any(y => y.MenuItemId == x.ALaCarte.MenuItemId))
					.Select(product => new ComboMeals
					{
						Name = product.Name,
						SectionTitle = section.Title,
						ALaCarte = product
					});

				sectionMeals = sectionMeals.Concat(outlierProducts);
			}

			comboMeals = Enumerable.Empty<List<ComboGroups>>().ToLookup(cg => cg.Select(x => x.Name)?.FirstOrDefault());
			standardMeals = Enumerable.Empty<Meal>().ToLookup(m => m.Name);
			beverages = new List<IGrouping<string, Drinks>>();

			switch (sectionTitle)
			{
				case MenuSections.FamilyMeals:
					comboMeals = sectionMeals.Where(x => x.Name != Constants.FamilyFeast).SelectMany(x => new[] { x.FamilyCombos },
									(x, meal) => new { x.Name, Meal = meal })
									.Where(x => x.Meal.Count > 0)
									.ToLookup(
										x => x.Name,
										x => x.Meal
									);
					break;
				case MenuSections.KidsJuniorMeals:
					comboMeals = sectionMeals.SelectMany(x => new[] { x.KidsJuniorMeals },
								 (x, meal) => new { x.Name, Meal = meal })
									.ToLookup(
										x => x.Name,
										x => x.Meal
									);
					break;
				case MenuSections.KingValueMeals:
					comboMeals = sectionMeals
											.Where(x => x.KingValueMeals.Any())
											.SelectMany(x => new[] { x.KingValueMeals },
														 (x, meal) => new { x.Name, Meal = meal })
											.ToLookup(
												x => x.Name,
												x => x.Meal
											);
					break;
				case MenuSections.ChickenBurgers:
				case MenuSections.Favourites:
					comboMeals = sectionMeals.Where(x => x.KingBoxMeals.Any()).SelectMany(x => new[] { x.KingBoxMeals },
								 (x, meal) => new { x.Name, Meal = meal })
									.ToLookup(
										x => x.Name,
										x => x.Meal
									);
					standardMeals = sectionMeals.Where(meal => !meal.KingBoxMeals.Any()).SelectMany(x => new[] { x.ALaCarte, x.MediumMeal, x.LargeMeal },
								 (x, meal) => new { x.Name, Meal = meal })
								.ToLookup(
									x => x.Name,
									x => x.Meal
								);
					break;
				case MenuSections.SidesAndDips:
					standardMeals = sectionMeals
						.SelectMany(meal => new[] { meal.ALaCarte, meal.MediumMeal, meal.LargeMeal }
							.Where(m => m is not null)
							.Select(m => new { meal.Name, Meal = m }))
						.ToLookup(x => x.Name, x => x.Meal)
						.GroupBy(x => sideGroups.FirstOrDefault(group => x.Key.Contains(group))
							?? ((x.Key.Contains("Dip") || x.Key.Contains("Sachet")) ? TSConstants.DipsAndSauces : x.Key))
						.SelectMany(group => group.SelectMany(meal => meal.Select(m => new { group.Key, Item = m })))
						.ToLookup(x => x.Key, x => x.Item);

					break;
				case MenuSections.Beverages:
					beverages = tsMenu.Beverages.Where(x => x.DrinkTags.Any(tag => tag.Contains("Cold Beverages")) 
					&& !x.Name.Contains("Pepsi Max Float"))
							.GroupBy(x => TSConstants.BeverageExclusions.Replace(x.Name, "").Trim());
					break;
				case MenuSections.Shakes:
					beverages = tsMenu.Beverages.Where(x => x.DrinkTags.Any(tag => tag.Contains("Shakes")))
					.GroupBy(x => TSConstants.BeverageExclusions.Replace(x.Name, "").Trim());
					break;
				case MenuSections.UpcomingPromos:
					standardMeals = sectionMeals.Where(meal => !meal.Name.Contains("King Box")).SelectMany(x => new[] { x.ALaCarte, x.MediumMeal, x.LargeMeal },
								 (x, meal) => new { x.Name, Meal = meal })
								.ToLookup(
									x => x.Name,
									x => x.Meal
								).GroupBy(x => sideGroups.FirstOrDefault(sideGroup => x.Key.Contains(sideGroup)) ?? x.Key)
									.SelectMany(grp => grp.SelectMany(x => x.Select(item => new { grp.Key, Item = item })))
									.ToLookup(x => x.Key, x => x.Item);
					beverages = beverages = tsMenu.Beverages.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name))
						.GroupBy(x => TSConstants.BeverageExclusions.Replace(x.Name, "").Trim()); ;
					break;
				default:
					standardMeals = sectionMeals.Where(meal => !meal.Name.Contains("King Box")).SelectMany(x => new[] { x.ALaCarte, x.MediumMeal, x.LargeMeal },
								 (x, meal) => new { x.Name, Meal = meal })
								.ToLookup(
									x => x.Name,
									x => x.Meal
								).GroupBy(x => sideGroups.FirstOrDefault(sideGroup => x.Key.Contains(sideGroup)) ?? x.Key)
									.SelectMany(grp => grp.SelectMany(x => x.Select(item => new { grp.Key, Item = item })))
									.ToLookup(x => x.Key, x => x.Item);
					break;
			}
		}


		private Item CreateStandardMealMainItem(IGrouping<string, Meal> meal, string sectionTitle)
		{
			var isDipsAndSauces = meal.Key.Contains(TSConstants.DipsAndSauces);
			var imageUrl = isDipsAndSauces
				? meal?.LastOrDefault()?.ALaCarte?.ImageUrl
				: meal.Count() > 3 || sectionTitle.Contains(TSConstants.Sides)
				? meal.FirstOrDefault()?.ALaCarte.ImageUrl
				: meal?.FirstOrDefault(x => x.Name.Contains(TSConstants.Medium))?.ALaCarte?.ImageUrl;

			var externalData = meal.Count() > 3 || sectionTitle.Contains(TSConstants.Sides)
				? meal.FirstOrDefault()?.ALaCarte.MenuItemId
				: meal?.FirstOrDefault(x => x.Name.Contains(TSConstants.Medium))?.Id ?? meal?.FirstOrDefault(x => x.Name.Contains(TSConstants.Medium))?.ALaCarte.MenuItemId;

			var defaultMeal = isDipsAndSauces
				? meal?.LastOrDefault()
				: meal.Count() > 3 || sectionTitle.Contains(TSConstants.Sides)
				? meal?.FirstOrDefault()
				: meal?.FirstOrDefault(x => x.Name.Contains(TSConstants.Medium));

			return new Item
			{
				id = meal.Key,
				title = new Title().CreateTitle(meal.Key),
				description = new Description().CreateDescription(meal.FirstOrDefault().ALaCarte.Description),
				image_url = imageUrl,
				external_data = externalData,
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(MainItemPricing(defaultMeal))
				}
			};
		}

		private Item CreateComboMealsMainItem(IGrouping<string, List<ComboGroups>> meal, bool isKidsJrMeals)
		{
			return new Item
			{
				id = meal.Key,
				title = new Title().CreateTitle(meal.Key),
				description = new Description().CreateDescription(meal.Select(x => x.Select(x => x.Description).FirstOrDefault()).FirstOrDefault()),
				image_url = meal.Select(x => x.Select(x => x.ImageUrl).FirstOrDefault()).FirstOrDefault(),
				external_data = meal.Select(x => x.Select(x => x.ComboMealId).FirstOrDefault()).FirstOrDefault(),
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(ComboMealMainItemPricing(meal, isKidsJrMeals))
				}
			};
		}

		private Item CreateKingValueMealsAlacarteItem(ComboMealItems item)
		{
			return new Item
			{
				id = item.MenuItemName,
				title = new Title().CreateTitle(item.MenuItemName),
				description = new Description().CreateDescription(item.Description),
				image_url = item.ImageUrl,
				external_data = item.MenuRefId,
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(item.AlaCarteItemPrices.FirstOrDefault().PriceInRandsAndCents)
				}
			};
		}

		private double ComboMealMainItemPricing(IGrouping<string, List<ComboGroups>> meal, bool kidsJrMeals)
		{
			double price = 0;
			if(meal.Key == TSConstants.MegaKingBox)
			{
				var comboMealItems = meal?.SelectMany(group => group.SelectMany(comboItems => comboItems.ComboMealItems));
				price = comboMealItems?
							.Select(item => item.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0)
							.Sum() ?? 0;
			}
			else
			{
				var defaultItems = meal?.FirstOrDefault()?.SelectMany(x => x.ComboMealItems).Where(x => x.IsDefault);

				price = defaultItems.SelectMany(x => x.ComboPrices.Select(x => x.PriceInRandsAndCents)).Sum();
			}

			return price;
		}

		private Item CreateBeveragesMainItem(IGrouping<string, Drinks> beverages)
		{
			return new Item
			{
				id = beverages.Key,
				title = new Title().CreateTitle(beverages.Key),
				description = new Description().CreateDescription(beverages.FirstOrDefault()?.Description),
				image_url = beverages.Select(x => x.ImageUrl).FirstOrDefault(),
				external_data = beverages.FirstOrDefault(x => x.Name.Contains(TSConstants.Medium))?.MenuItemId ?? beverages.FirstOrDefault()?.MenuItemId,
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(BeveragesMainItemPricing(beverages))
				}
			};
		}
		public double BeveragesMainItemPricing(IGrouping<string, Drinks> beverages)
		{
			double price = 0;
			price = beverages.FirstOrDefault(x => x.Name.Contains(TSConstants.Medium)) is not null 
				? beverages.FirstOrDefault(x => x.Name.Contains(TSConstants.Medium)).Prices.FirstOrDefault().PriceInRandsAndCents
				: beverages.FirstOrDefault().Prices.FirstOrDefault().PriceInRandsAndCents;
			return price;
		}

		public double MainItemPricing(Meal? meal)
		{

			var mainItem = meal?.ALaCarte.Prices.FirstOrDefault()?.PriceInRandsAndCents;
			var defaultSide = meal?.Sides is not null ? meal?.Sides.FirstOrDefault(side => side.IsDefault)?.Prices.FirstOrDefault()?.PriceInRandsAndCents : 0;
			var defaultDrink = meal?.Drinks is not null ? meal?.Drinks.FirstOrDefault(drink => drink.IsDefault)?.Prices.FirstOrDefault()?.PriceInRandsAndCents : 0;
			double price = (double)mainItem + (double)defaultSide + (double)defaultDrink;
			
			return price;
		}

		private IEnumerable<Variant> CreateStandardMealVariants(IGrouping<string, Meal> meals, Item mainMenuItem, string section)
		{
			var variants = new List<Variant>();

			foreach (var variant in meals)
			{
				variants.Add(CreateVariant(variant, mainMenuItem, section));
			}
			
			return variants;
		}

		private Variant CreateVariant(Meal meal, Item mainMealItem, string section)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();
			
			var condimentGroups = meal.IsPromo
					? meal.ALaCarte.CondimentGroups.Condiments.Where(condiment => condiment.CondimentGroupRefId != 251)
					: meal.ALaCarte.CondimentGroups.Condiments.OrderByDescending(x => x.CondimentGroupRefId);

			var sides = meal.IsPromo && meal.Sides is not null ?
				meal.Sides.Where(side => side.IsDefault).ToList()
				: _halaal && meal.Sides is not null
				? meal.Sides.Where(side => !side.Name.Contains(TSConstants.Bacon)).ToList()
				: meal.Sides;

			var drinks = meal.Drinks is null
				? null
				: meal.IsPromo
				? meal.Drinks.Where(drink => drink.IsDefault).ToList()
				: GetFilteredDrinks(meal.Drinks);

			var item = new Item()
			{
				id = meal.IsPromo ? $"{meal.ALaCarte.Name} {meal.Name}-{meal.Id} - Promo" : $"{meal.ALaCarte.Name} {meal.Name}-{menuItemId++}",
				title = meal.ALaCarte.Name != meal.Name 
				? new Title().CreateTitle($"{meal.ALaCarte.Name} {meal.Name}")
				: new Title().CreateTitle($"{meal.ALaCarte.Name}"),
				external_data = string.IsNullOrEmpty(meal.Id) 
				? $"{meal.ALaCarte.MenuItemId} : {meal.ALaCarte.Prices.FirstOrDefault().FormattedPrice}"
				: $"{meal.Id} - {meal.ALaCarte.MenuItemId} : {meal.ALaCarte.Prices.FirstOrDefault().FormattedPrice}",
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(VariantPricing(meal, mainMealItem))
				}
			};

			//burger modifiers
			if (meal.Name.Contains("Only"))
			{
				foreach (var condimentGroup in condimentGroups)
				{
					var burgerModifiers = BurgerModifierItems(condimentGroup, meal.Name, item, meal.IsPromo);
					variantModifierItems.AddRange(burgerModifiers);
					variantModifierGroups.Add(CreateVariantModifierGroup(condimentGroup.Name, condimentGroup.MinimumCount, condimentGroup.MaximumCount, burgerModifiers, item.title.translations.FirstOrDefault().Value));
				}
			}
			else
			{
				if (condimentGroups is not null && condimentGroups.Any())
				{
					foreach (var condimentGroup in condimentGroups)
					{
						//burger modifiers
						var burgerModifiers = BurgerModifierItems(condimentGroup, meal.Name, item, meal.IsPromo);
						variantModifierItems.AddRange(burgerModifiers);
						variantModifierGroups.Add(CreateVariantModifierGroup(condimentGroup.Name, condimentGroup.MinimumCount, condimentGroup.MaximumCount, burgerModifiers, item.title.translations.FirstOrDefault().Value));
					}
				}

				if (sides is not null && sides.Any())
				{
					var sideModifierItems = SideModifierItems(sides, meal.Name, item, meal.IsPromo);
					variantModifierItems.AddRange(sideModifierItems);
					variantModifierGroups.Add(CreateVariantModifierGroup(meal.Sides.FirstOrDefault().GroupName, 1, 1, sideModifierItems, meal.Name));

					var hasCondiments = sides.FirstOrDefault()?.CondimentGroups?.Condiments.Any() ?? false;

					if(hasCondiments)
					{
						var condimentItems = sides.FirstOrDefault()?.CondimentGroups?.Condiments.ToList();

						foreach (var condiment in condimentItems)
						{
							var sideCondiments = BurgerModifierItems(condiment, meal.Name, item, false);
							variantModifierItems.AddRange(sideCondiments);
							variantModifierGroups.Add(CreateVariantModifierGroup(condiment.Name, 0, condiment?.CondimentRefItems.Count() ?? 0, sideCondiments, meal.Name, condiment?.CondimentGroupRefId));

							var condimentGroup = variantModifierGroups.Where(x => x.title.translations.FirstOrDefault().Value == 
								(string.IsNullOrEmpty(condiment?.Name) ? "Choose Free Dips" : condiment?.Name));
							if (condimentGroup.Any())
							{
								foreach(var side in sides)
								{
									sideModifierItems.Where(x => x.title.translations.FirstOrDefault().Value == side.Name).Select(x => x.modifier_group_ids.ids).FirstOrDefault()
											.Add(condimentGroup
											.Select(x => x.id).FirstOrDefault());
								}
							}
						}


					}
				}

				if (drinks is not null && drinks.Any())
				{
					var drinkModifierItems = DrinkModifierItems(drinks, meal.Name, item, meal.IsPromo);
					variantModifierItems.AddRange(drinkModifierItems);
					variantModifierGroups.Add(CreateVariantModifierGroup(meal.Drinks.FirstOrDefault().GroupName ?? string.Empty, 1, 1, drinkModifierItems, meal.Name));
				}
			}

			if(section == MenuSections.SidesAndDips.Humanize() && !TSConstants.SideDipGroups.Any(meal.ALaCarte.Name.Contains))
			{
				if(meal.ALaCarte.Name.Contains(TSConstants.MozzarellaSticks) || meal.ALaCarte.Name.Contains(TSConstants.Fries))
				{
					var groupCount = variantModifierGroups.Select(group => group.id.Contains("SACHET")).Count();
					if (groupCount > 1)
					{
						item.modifier_group_ids.ids.AddRange(variantModifierGroups.Take(2).Where(group => group.id.Contains("SACHET")).Select(x => x.id));
					}
				}
						
				item.modifier_group_ids.ids.AddRange(variantModifierGroups.Where(group => !group.title.translations.FirstOrDefault().Value.Contains("SACHET")).Select(x => x.id));
			}
			else
			{
				item.modifier_group_ids.ids.AddRange(variantModifierGroups.Where(group => !group.title.translations.FirstOrDefault().Value.Contains("SACHET")).Select(x => x.id));
			}

			return new Variant()
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};
		}

		private List<Drinks> GetFilteredDrinks(List<Drinks> drinks)
		{               
			bool noShakes = _noShakes && !_petBottle;         // TS_Classic_NoShakes
			bool classic = !_noShakes && !_petBottle;               // TS_Classic

			bool noShakesPet =_noShakes && _petBottle;           // TS_Classic_NoShakes_PET
			bool classicPet = !_noShakes && _petBottle;          // TS_Classic_PET

			var filteredDrinks = true switch
			{
				_ when classic => drinks?.Where(drink =>
									!drink.Name.Contains("500ml")
									&& !drink.DrinkTags.Any(tag => tag.Contains(Constants.HotBeverage))).ToList(),
				_ when classicPet => drinks?.Where(drink =>
									!drink.DrinkTags.Any(tag => tag.Contains(Constants.HotBeverage))).ToList(),
				_ when noShakes => drinks?.Where(drink =>
									!drink.Name.Contains("500ml")
									&& !drink.Name.Contains(TSConstants.Shakes, StringComparison.OrdinalIgnoreCase)
									&& !drink.DrinkTags.Any(tag => tag.Contains(Constants.HotBeverage))).ToList(),
				_ when noShakesPet => drinks?.Where(drink =>
									!drink.Name.Contains(TSConstants.Shakes, StringComparison.OrdinalIgnoreCase)
									&& !drink.DrinkTags.Any(tag => tag.Contains(Constants.HotBeverage))).ToList(),
				_ => new List<Drinks>()
			};

			return filteredDrinks;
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

		private List<Item> BurgerModifierItems(Condiments condiments, string mealName, Item mainItem, bool isPromo)
		{
			var variantModifierItems = new List<Item>();

			var filteredCondiments = _halaal ? condiments.CondimentRefItems.Where(item => !item.Name.Contains(TSConstants.Bacon))
				.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty)
				: condiments.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty);

			if(filteredCondiments.Any())
			{
				foreach (var item in filteredCondiments)
				{
					var price = item.Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();

					var id = $"{mainItem.id} - {mealName} - {menuItemId++}";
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

		private List<Item> SideModifierItems(List<Sides> sides, string mealName, Item mainItem, bool isPromo)
		{
			var variantModifierItems = new List<Item>();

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
					}
				});
			}
			return variantModifierItems;
		}

		private List<Item> DrinkModifierItems(List<Drinks> drinks, string mealName, Item mainItem, bool isPromo)
		{
			var variantModifierItems = new List<Item>();

			foreach (var drink in drinks.Where(drink => !drink.DrinkTags.Any(tag => tag.Contains("Hot Beverages"))))
			{
				var defaultPrice = drinks.Where(x => x.IsDefault).FirstOrDefault().Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();
				var price = drink.Prices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();

				var id = $"{mainItem.id} - {drink.MenuItemId} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(drink.Name),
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

		private List<Variant> CreateComboMealVariants(
					IGrouping<string, List<ComboGroups>> comboGroups, Item mainMenuItem, bool isKingBoxMeals, bool isKidsJrMeals, bool isFamilyMeals, bool isKingValueMeals)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();
			var variants = new List<Variant>();
			var mainItemCheckComplete = false;
			var mainItemCount = 0;

			var item = new Item
			{
				id = $"{mainMenuItem.title.translations.FirstOrDefault().Value} - {menuItemId++}",
				title = new Title().CreateTitle(mainMenuItem.title.translations.FirstOrDefault().Value),
				external_data = $"{comboGroups.Select(x => x.Select(x => x.ComboMealId).FirstOrDefault()).FirstOrDefault()} - {comboGroups.Select(x => x.Select(x => x.ComboMealItems.FirstOrDefault()?.MenuRefId).FirstOrDefault()).FirstOrDefault()}" +
				$" : {comboGroups.FirstOrDefault()?.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.ComboPrices.FirstOrDefault()?.FormattedPrice}",
				price_info = new Price_Info
				{
					price = 0
				}
			};


			if (isKidsJrMeals)
			{
				if(comboGroups.SelectMany(x => x).Select(x => x.ComboMealItems.Select(x => x.CondimentsGroups.Condiments.Any())).Any())
				{
					foreach(var group in comboGroups.SelectMany(x => x).Where(x => x.IsMainItem).Select(x => x.ComboMealItems.Select(x => x.CondimentsGroups).FirstOrDefault()))
					{
						foreach(var condiment in group.Condiments)
						{
							var mainItemModifiers = BurgerModifierItems(condiment, comboGroups.Key, mainMenuItem, false);
							variantModifierItems.AddRange(mainItemModifiers);
							variantModifierGroups.Add(CreateVariantModifierGroup(condiment.Name, condiment.MinimumCount, condiment.MaximumCount, mainItemModifiers, item.title.translations.FirstOrDefault().Value, condiment.CondimentGroupRefId));
						}
					}
				}

				foreach (var group in comboGroups.SelectMany(x => x).Where(x => !x.IsMainItem))
				{
					//Sides, Drinks
					var sideDrinkGroups = VariantModifierItems(group, isKidsJrMeals, isKingBoxMeals, ref mainItemCheckComplete, ref mainItemCount);
					variantModifierItems.AddRange(sideDrinkGroups);
					variantModifierGroups.Add(CreateVariantModifierGroup(group.Name, 1, 1, sideDrinkGroups, item.title.translations.FirstOrDefault().Value));


					if(group.Name.Contains(TSConstants.Sides))
					{
						if (group.ComboMealItems.Any(item => item.CondimentsGroups.Condiments.Any()))
						{
							foreach (var condimentGroups in group.ComboMealItems.Select(item => item.CondimentsGroups.Condiments))
							{
								foreach(var condimentGroup in condimentGroups)
								{
									var sideCondiments = BurgerModifierItems(condimentGroup, TSConstants.Sides, item, false);
									variantModifierItems.AddRange(sideCondiments);
									variantModifierGroups.Add(CreateVariantModifierGroup(condimentGroup.Name, condimentGroup.MinimumCount, condimentGroup.MaximumCount, sideCondiments, condimentGroup.Name,
										condimentGroup.CondimentGroupRefId));

									var condiments = variantModifierGroups.Where(x => x.title.translations.FirstOrDefault().Value == 
									(!string.IsNullOrEmpty(condimentGroup.Name) ? condimentGroup.Name : "Choose Free Dips"));
									if (condiments.Any())
									{
										sideDrinkGroups.Where(x => x.title.translations.FirstOrDefault().Value == "Small Fries").Select(x => x.modifier_group_ids.ids).FirstOrDefault()
												.Add(condiments
												.Select(x => x.id).FirstOrDefault());

									}
								}
							}
						}
					}
				}
			}

			if(isFamilyMeals || comboGroups.Key == TSConstants.MegaKingBox)
			{
				foreach (var group in comboGroups.SelectMany(x => x))
				{
					//Burgers
					var burgers = VariantModifierItems(group, false, false, ref mainItemCheckComplete, ref mainItemCount, isFamilyMeals);
					variantModifierItems.AddRange(burgers);
					variantModifierGroups.Add(CreateVariantModifierGroup(group.Name, 1, 1, burgers, item.title.translations.FirstOrDefault().Value));

					foreach (var modifier in group.ComboMealItems.Where(x => _halaal ? !x.MenuItemName.Contains(TSConstants.Bacon) && !group.Name.Contains(Constants.Beverages) :
					!group.Name.Contains(Constants.Beverages)))
					{
						foreach (var condiment in modifier.CondimentsGroups.Condiments.OrderByDescending(x => x.CondimentGroupRefId))
						{
							var burgerModifiers = BurgerModifierItems(condiment, mainMenuItem.title.translations.FirstOrDefault().Value, mainMenuItem, false);
							variantModifierItems.AddRange(burgerModifiers);
							variantModifierGroups.Add(CreateVariantModifierGroup(condiment.Name, condiment.MinimumCount, condiment.MaximumCount, burgerModifiers, item.title.translations.FirstOrDefault().Value, condiment.CondimentGroupRefId));

							var condimentGroup = variantModifierGroups.LastOrDefault(x => x.title.translations.FirstOrDefault().Value == condiment.Name);
							if (condimentGroup is not null)
							{
								burgers.Where(x => x.title.translations.FirstOrDefault().Value == modifier.MenuItemName).Select(x => x.modifier_group_ids.ids).FirstOrDefault()
											.Add(condimentGroup.id);
							}
						}
					}
				}
			}

			if((isKingBoxMeals && comboGroups.Key != TSConstants.MegaKingBox) || isKingValueMeals)
			{
				foreach (var burger in comboGroups.SelectMany(x => x).Where(x => x.IsKingBoxMainItem))
				{
					foreach (var condimentGroup in burger.ComboMealItems.FirstOrDefault().CondimentsGroups.Condiments.OrderByDescending(x => x.CondimentGroupRefId))
					{
						var burgerModifiers = BurgerModifierItems(condimentGroup, burger.Name, mainMenuItem, false);
						variantModifierItems.AddRange(burgerModifiers);
						variantModifierGroups.Add(CreateVariantModifierGroup(condimentGroup.Name, 0, condimentGroup.CondimentRefItems.Count(), burgerModifiers, item.title.translations.FirstOrDefault().Value));
					}
				}

				foreach (var comboGroup in comboGroups.SelectMany(x => x).Where(x => !x.IsMainItem))
				{
					//Burgers
					var burgers = VariantModifierItems(comboGroup, isKidsJrMeals, isKingBoxMeals, ref mainItemCheckComplete, ref mainItemCount);
					variantModifierItems.AddRange(burgers);
					variantModifierGroups.Add(CreateVariantModifierGroup(comboGroup.Name, 1, 1, burgers, item.title.translations.FirstOrDefault().Value));

					if((comboGroup.Name.Contains(TSConstants.Sides) || comboGroup.Name.Contains("T-Shirt") || comboGroup.Name.Contains(TSConstants.Fries)) && comboGroup.ComboMealItems.Any(item => item.CondimentsGroups.Condiments.Any()))
					{
						foreach(var comboMealItem in comboGroup.ComboMealItems)
						{
							foreach (var condiment in comboMealItem.CondimentsGroups.Condiments)
							{
								var sideCondiments = BurgerModifierItems(condiment, TSConstants.Sides, item, false);
								variantModifierItems.AddRange(sideCondiments);
								variantModifierGroups.Add(CreateVariantModifierGroup(condiment.Name, 0, condiment?.MaximumCount ?? 0, sideCondiments, condiment?.Name, condiment?.CondimentGroupRefId));

								var condimentGroup = variantModifierGroups.Where(x => x.title.translations.FirstOrDefault().Value == (string.IsNullOrEmpty(condiment.Name) ? "Choose Free Dips"
								: condiment.Name));
								if (condimentGroup.Any() && burgers.Any(item => item.title.translations.FirstOrDefault().Value == comboMealItem.MenuItemName))
								{
									burgers.Where(x => x.title.translations.FirstOrDefault().Value == comboMealItem.MenuItemName).Select(x => x.modifier_group_ids.ids).FirstOrDefault()
											.Add(condimentGroup
											.Select(x => x.id).FirstOrDefault());

								}
							}
						}
					}
				}
			}

			if (isFamilyMeals || isKidsJrMeals || isKingValueMeals || isKingBoxMeals)
			{
				if(isFamilyMeals || comboGroups.Key == TSConstants.MegaKingBox)
					item.modifier_group_ids.ids.AddRange(variantModifierGroups.Where(x => x.quantity_info.quantity.max_permitted == 1).Select(x => x.id));
				else
					item.modifier_group_ids.ids.AddRange(variantModifierGroups.Where(x => !x.title.translations.FirstOrDefault().Value.Contains("SACHET")
					&& !x.title.translations.FirstOrDefault().Value.Contains("size")).Select(x => x.id));
			}
			else
			{
				item.modifier_group_ids.ids.AddRange(variantModifierGroups.Select(x => x.id));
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

		public Variant CreateAlacarteVariant(ComboMealItems comboMealItem, Item alacarteItem)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();

			var item = new Item
			{
				id = $"{alacarteItem.title.translations.FirstOrDefault().Value} - {menuItemId++}",
				title = new Title().CreateTitle(alacarteItem.title.translations.FirstOrDefault().Value),
				external_data = $"{comboMealItem.MenuRefId} : {comboMealItem?.AlaCarteItemPrices.FirstOrDefault()?.FormattedPrice}",
				price_info = new Price_Info
				{
					price = 0
				}
			};

			foreach (var condimentGroup in comboMealItem?.CondimentsGroups?.Condiments?.OrderByDescending(x => x.CondimentGroupRefId))
			{
				var burgerModifiers = BurgerModifierItems(condimentGroup, comboMealItem.MenuItemName, alacarteItem, false);
				variantModifierItems.AddRange(burgerModifiers);
				variantModifierGroups.Add(CreateVariantModifierGroup(condimentGroup.Name, 0, condimentGroup.CondimentRefItems.Count(), burgerModifiers, alacarteItem.title.translations.FirstOrDefault().Value));
			}

			item.modifier_group_ids.ids.AddRange(variantModifierGroups.Select(x => x.id));
			var variant = new Variant
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};

			return variant;
		}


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
				title = new Title().CreateTitle(beverage.Name),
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

		private List<Item> VariantModifierItems(ComboGroups variantGroup, bool kidsJrMeals, bool kingBoxMeals, ref bool mainItemCheckComplete, ref int mainItemCount, bool isFamilyMeal = false)
		{
			var variantModifierItems = new List<Item>();

			var items = GetFilteredComboItems(variantGroup);

			var defaultPrice = items.Where(x => x.IsDefault).SelectMany(x => x.ComboPrices.Select(x => x.PriceInRandsAndCents)).Sum();

			foreach (var item in items)
			{
				var price = variantGroup.IsMegaKingBox
					? 0
					: item.ComboPrices.Select(x => x.PriceInRandsAndCents).FirstOrDefault();
				var id = $"{variantGroup.Name} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(item.MenuItemName),
					external_data = (isFamilyMeal && IsMainItem(ref mainItemCheckComplete, ref mainItemCount, variantGroup)) 
						|| (variantGroup.IsMegaKingBox && variantGroup.IsMainGroup)
					? $"{item.MenuRefId}{Constants.MainItemIdentifier} : {item.ComboPrices.FirstOrDefault()?.FormattedPrice}" 
					: $"{item.MenuRefId} : {item.ComboPrices.FirstOrDefault()?.FormattedPrice}",
					price_info = new Price_Info
					{
						price = item.IsDefault || (price - defaultPrice < 0 && item.MenuItemName != "No Toy") || variantGroup.IsMegaKingBox
						? 0
						: (int)Math.Round(price - defaultPrice)
					}
				});
				
			}
			return variantModifierItems;
		}

		private IEnumerable<ComboMealItems> GetFilteredComboItems(ComboGroups comboGroups)
		{
			bool halaalNoShakes = _halaal && _noShakes && !_petBottle;           // TS_Halaal_NoShakes
			bool halaal = _halaal && !_noShakes && !_petBottle;                 //	TS_Halaal
			bool classicNoShakes = !_halaal && _noShakes && !_petBottle;         // TS_Classic_NoShakes
			bool classic = !_halaal && !_noShakes && !_petBottle;               // TS_Classic

			bool halaalNoShakesPet = _halaal && _noShakes && _petBottle;            // TS_Halaal_NoShakes_PET
			bool halaalPet = _halaal && !_noShakes && _petBottle;           // TS_Halaal_PET
			bool classicNoShakesPet = !_halaal && _noShakes && _petBottle;           // TS_Classic_NoShakes_PET
			bool classicPet = !_halaal && !_noShakes && _petBottle;          // TS_Classic_PET

			var comboMealItems = true switch
			{
				_ when classic => comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains("500ml")
									&& !item.Tags.Any(tag => tag.Contains(Constants.HotBeverage))),
				_ when classicNoShakes => comboGroups.ComboMealItems.Where(item =>
											!item.MenuItemName.Contains(TSConstants.Shakes, StringComparison.OrdinalIgnoreCase)
											&& !item.MenuItemName.Contains("500ml")
											&& !item.Tags.Any(tag => tag.Contains(Constants.HotBeverage))),

				_ when halaal => comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon)
											&& !item.MenuItemName.Contains("500ml")
											&& !item.Tags.Any(tag => tag.Contains(Constants.HotBeverage))),
				_ when halaalNoShakes => comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon)
											&& !item.MenuItemName.Contains("500ml")
											&& !item.MenuItemName.Contains(TSConstants.Shakes, StringComparison.OrdinalIgnoreCase)
											&& !item.Tags.Any(tag => tag.Contains(Constants.HotBeverage))),

				_ when classicPet => comboGroups.ComboMealItems.Where(item => !item.Tags.Any(tag => tag.Contains(Constants.HotBeverage))),
				_ when classicNoShakesPet => comboGroups.ComboMealItems.Where(item =>
												!item.MenuItemName.Contains(TSConstants.Shakes, StringComparison.OrdinalIgnoreCase)
												&& !item.Tags.Any(tag => tag.Contains(Constants.HotBeverage))),
				_ when halaalPet => comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon)
											&& !item.Tags.Any(tag => tag.Contains(Constants.HotBeverage))),
				_ when halaalNoShakesPet => comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon)
												&& !item.MenuItemName.Contains(TSConstants.Shakes, StringComparison.OrdinalIgnoreCase)
												&& !item.Tags.Any(tag => tag.Contains(Constants.HotBeverage))),
				_ => new List<ComboMealItems>()
			};

			return comboMealItems;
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
