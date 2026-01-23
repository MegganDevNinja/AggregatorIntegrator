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
using PoS.TransactionServices.DTO;
using UberEats;
using UberEats.Menu;
using Utilities.Interfaces;
using Utilities.MenuBase;
using Utilities.Models;
using static Utilities.Enums;
using Entity = UberEats.Menu.Entity;
using UberEatsStore = UberEats.Order;

namespace Utilities.MenuGenerators.UberEats
{
	public class TransactionServicesMenuGenerator : TSMenuBase
	{
		private readonly UberService _uberService;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly IMenuGeneratorBuilder _menuGeneratorBuilder;
		private readonly IVariantStrategyFactory _variantStrategyFactory;
		private readonly Repository _repository;
		private readonly IFeatureManager _featureManager;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private int menuItemId = 1;
		private bool _noShakes;
		private bool _petBottle;

		public TransactionServicesMenuGenerator(ILogger<TransactionServicesMenuGenerator> logger, TransactionService transactionService, UberService uberService,
			IOptions<MenuGenerationSettings> menuGenerationSettings, Repository repository, IFeatureManager featureManager, IMenuGeneratorBuilder menuGeneratorBuilder,
			IVariantStrategyFactory variantStrategyFactory, ITSMenuBuilder menuBuilder) : base(logger, transactionService, menuBuilder, menuGeneratorBuilder)
		{
			_uberService = uberService;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_logger = logger;
			_repository = repository;
			_featureManager = featureManager;
			_menuGeneratorBuilder = menuGeneratorBuilder;
			_variantStrategyFactory = variantStrategyFactory;
		}


		public async Task<List<MenuResponseModel>> CreateUberEatsMenu()
		{
			var tsStores = await _repository.GetStores();
			var uberStores = await _uberService.GetAllStores();

			//Generate menu only once per menu type i.e. Classic, Halaal etc.
			var generatedMenus = new List<(UberEatsMenu, string)>();
			var cachedMenuStoreIds = new ConcurrentDictionary<string, Result<bool>>();

			foreach (var detail in _menuGenerationSettings.UberEats.TSMenuDetail)
			{
				var processMenu = await ProcessMenuDetailAsync(detail, cachedMenuStoreIds, generatedMenus);

				if (!processMenu.Any())
				{
					_logger.LogInformation("UberEats menu generation failed, please try again...");
					return null;
				}
			}

			var allStoresHours = await _repository.Get<StoreHours>();

			var menuResponseList = await HandleMenuUpload(tsStores, uberStores, generatedMenus.ToList(), allStoresHours.Value);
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
				.InjectPopulatedMenu(BuildMenuAsync(storeId, TSConstants.UberEatsRevenueCentre))
				.BuildMenu();

			return tsMenu;
		}


		public async Task<List<(UberEatsMenu, string)>> ProcessMenuDetailAsync(TSMenuDetail detail, ConcurrentDictionary<string, Result<bool>> cachedMenuStoreIds, List<(UberEatsMenu, string)> generatedMenus)
		{

			if (!cachedMenuStoreIds.ContainsKey(detail.StoreId))
			{
				var tsMenuResult = await GetMenuAsync(detail.StoreId, TSConstants.UberEatsRevenueCentre);

				if (tsMenuResult.IsFailure)
				{
					_logger.LogInformation("TS menu could not be retrieved, please try again...");
					return new List<(UberEatsMenu, string)>();
				}

				cachedMenuStoreIds.TryAdd(detail.StoreId, tsMenuResult.IsSuccess);
			}

			IsHalaalMenu(detail.MenuType);
			_noShakes = IncludeShakes(detail.MenuType);
			_petBottle = IsPetBottleStore(detail.MenuType);

			var customBuiltMenu = BuildMenuAsync(detail.StoreId, TSConstants.UberEatsRevenueCentre);
			var uberMenu = await PopulateUberEatsMenu(customBuiltMenu, detail.MenuType, detail.StoreId);

			generatedMenus.Add((uberMenu, detail.MenuType));
			return generatedMenus;
		}


		private async Task<List<MenuResponseModel>> HandleMenuUpload(List<OheicsStore> oheicsUberStores, Result<UberEatsStore.GetStoresResponse> uberStores, List<(UberEatsMenu, string)> menus, List<StoreHours> allStoresHours)
		{
			var menuResponseModelList = new List<MenuResponseModel>();
			//Use semaphore slim to not overload the uber eats endpoint with too many requests and try to optimize performance
			var semaphore = new SemaphoreSlim(10);

			//Cache menus
			var menuMappings = new Dictionary<string, UberEatsMenu>();

			foreach (var menu in menus)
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

					menuType = GetStoreMenuType(x.oheicsUberStore);

					var menuName = string.Join("_", menuType);

					try
					{
						if (menuMappings.TryGetValue(menuName, out var selectedMenu))
						{
							//Set store availability for non-24 hour stores from db
							if (!x.oheicsUberStore.IsTwentyFourHour)
							{
								var standardMenu = selectedMenu.menus.FirstOrDefault(menu => menu.id == "standardMenu");

								if(standardMenu?.service_availability is not null && standardMenu.service_availability.Count > 0)
								{
									GetStoreAvailibility(x.uberStore.merchant_store_id, standardMenu?.service_availability, allStoresHours);
								}
							}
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

		private List<string> GetStoreMenuType(OheicsStore tsStore)
		{
			var menuTypeList = new List<string> { tsStore.MenuType };

			if (tsStore.PET)
				menuTypeList.Add(TSConstants.PET);

			if (tsStore.NoShakes)
				menuTypeList.Add(TSConstants.NoShakes);

			if (tsStore.IsFullMenu)
				menuTypeList.Add(TSConstants.FullMenuType);

			if (tsStore.IsTwentyFourHour)
				menuTypeList.Add(TSConstants.TwentyFourHourMenu);

			return menuTypeList;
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
							menuResponseModels?.Add(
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

		private void GetStoreAvailibility(string storeId, List<Service_Availability> serviceAvailability, List<StoreHours> allStoresHours)
		{

            var storeHours = allStoresHours.FirstOrDefault(x => x.BkId == storeId.Trim());
            
			if (storeHours is null)
				throw new ArgumentNullException($"Could not find store hours for store ID: {storeId}");

            foreach (var (day, hours) in storeHours.StoreHoursData)
            {
                var availability = serviceAvailability.FirstOrDefault(x =>
                    x.day_of_week.Equals(day, StringComparison.OrdinalIgnoreCase));

                if (availability is null)
                    throw new ArgumentNullException($"No service availability found for day: {day} in store: {storeId}");

                var endTime = hours.Split('-')[1];

                foreach (var period in availability.time_periods)
                    period.end_time = endTime;
            }
        }

		private async Task<UberEatsMenu> PopulateUberEatsMenu(TSMenu tsMenu, string menuType, string storeId)
		{
			menuItemId = 1;
			var uberMenu = new UberEatsMenu()
			{
				display_options = new Display_Options()
				{
					disable_item_instructions = true
				}
			};

			var standardMenu = new Menu();
			var standardLimitedMenu = new Menu();
			var limitedMenu24Hour = new Menu();
			var fullDayMenu24Hour = new Menu();
			var afterHoursMenu24Hour = new Menu();
			var categories = new List<Category>();
			var limitedMenuCategories = new List<Category>();

			// Configure 24h stores
			if (menuType.Contains(TSConstants.TwentyFourHourMenu, StringComparison.OrdinalIgnoreCase))
				Configure24HoursStoreMenu(menuType, uberMenu, ref limitedMenu24Hour, ref fullDayMenu24Hour, ref afterHoursMenu24Hour);
			else
				ConfigureStandardStoreMenu(menuType, uberMenu, ref standardMenu, ref standardLimitedMenu);

			tsMenu = _menuGeneratorBuilder
				.InjectPopulatedMenu(tsMenu)
				.ConfigureEspressoBeverages(TSConstants.UberEatsRevenueCentre)
				.ConfigurePromos()
				.BuildMenu();

			var menuSections = GetMenuSections(menuType, tsMenu);

			foreach (var section in menuSections)
			{
				var title = section.StrippedTitle;
				var entities = new List<Entity>();

				var orderedMeals = section.ComboMeals
					.OrderBy(meal =>
					{
						var tag = meal.Tags?.FirstOrDefault(e => e.StartsWith("03", StringComparison.OrdinalIgnoreCase));
						if (string.IsNullOrEmpty(tag)) return int.MaxValue;

						var parts = tag.Split('-');
						if (parts.Length >= 2 && int.TryParse(parts[1], out var order))
							return order;

						return int.MaxValue;
					});

				foreach (var meal in orderedMeals)
				{
					var name = meal.Name;
					ConfigurePromoMeal(section, meal);

					var mainItem = CreateMainItem(meal, menuType);
					var variants = CreateVariants(meal, mainItem.price_info);
					var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

					mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
					uberMenu.modifier_groups.Add(modifierGroup);
					uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

					uberMenu.items.Add(mainItem);
					uberMenu.items.AddRange(variants.Select(x => x.Item));
					uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
					entities.Add(mainItem.AsEntity());
				}

				ConfigureStoreMenuCategories(categories, limitedMenuCategories, section, entities);
			}

			//Assign categories to specific menus
			AssignStoreMenuCategories(menuType, standardMenu, standardLimitedMenu, limitedMenu24Hour, fullDayMenu24Hour, afterHoursMenu24Hour, categories, limitedMenuCategories);

			uberMenu.categories.AddRange(categories.Where(cat => cat.entities.Count > 0));
			uberMenu.categories.AddRange(limitedMenuCategories.Where(cat => cat.entities.Count > 0));
			return uberMenu;
		}

		private static void AssignStoreMenuCategories(string menuType, Menu standardMenu, Menu standardLimitedMenu, Menu limitedMenu, Menu fullDayMenu, Menu afterHoursMenu, 
			List<Category> categories, List<Category> limitedMenuCategories)
		{
			if (menuType.Contains(TSConstants.TwentyFourHourMenu, StringComparison.OrdinalIgnoreCase))
			{
				fullDayMenu.category_ids.AddRange(categories.Select(x => x.id));
				afterHoursMenu.category_ids.AddRange(categories.Select(x => x.id));
				limitedMenu.category_ids.AddRange(limitedMenuCategories.Select(lm => lm.id));
			}
			else
			{
				standardMenu.category_ids.AddRange(categories.Select(cat => cat.id));
                standardLimitedMenu.category_ids.AddRange(limitedMenuCategories.Select(cat => cat.id));
            }
		}

		private void ConfigureStoreMenuCategories(List<Category> categories, List<Category> limitedMenuCategories, Section section, List<Entity> entities)
		{
			var limitedEntites = entities.Where(ent => ent.is_breakfast || ent.is_limited).ToList();
			var standardEntities = entities.Where(ent => !ent.is_breakfast).ToList();

			if(limitedEntites.Count > 0)
			{
                limitedMenuCategories.Add(new Category
                {
                    order_index = section.OrderIndex,
                    id = _uniqueNumberGenerator.Next().ToString(),
                    title = new Title().CreateTitle(section.StrippedTitle),
                    entities = limitedEntites
                });
            }

			if(standardEntities.Count > 0)
			{
                categories.Add(new Category
                {
                    order_index = section.OrderIndex,
                    id = _uniqueNumberGenerator.Next().ToString(),
                    title = new Title().CreateTitle(section.StrippedTitle),
                    entities = standardEntities
                });
            }
		}

		private void ConfigureStandardStoreMenu(string menuType, UberEatsMenu uberMenu, ref Menu standardMenu, ref Menu standardLimitedMenu)
		{
            var days = _menuGenerationSettings.UberEats.DaysOfWeek;
			var fullMenu = menuType.Contains(TSConstants.FullMenuType);
            
			if (!fullMenu)
			{
                standardLimitedMenu = new Menu
                {
                    title = new Title { translations = new Dictionary<string, string> { { "en_us", $"{MenuName} - Limited Menu" } } },
                    id = "standardLimitedMenu",
                    service_availability = days.Select(day => new Service_Availability
                    {
                        day_of_week = day,
                        time_periods = new List<Time_Periods>
						{
							new Time_Periods
							{
								start_time = "07:00",
								end_time = "11:00"
							}
						}
                    }).ToList()
                };

                uberMenu.menus.Add(standardLimitedMenu);
            }
            
            standardMenu = new Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", $"{MenuName} - {menuType}" } } },
				id = "standardMenu",
                service_availability = days.Select(day => new Service_Availability
                {
                    day_of_week = day,
                    time_periods = new List<Time_Periods>
                    {
                        new Time_Periods
                        {
                            start_time = !fullMenu ? "11:00" : "07:00"
                        }
                    }
                }).ToList()
            };
            uberMenu.menus.Add(standardMenu);
		}

		private void Configure24HoursStoreMenu(string menuType, UberEatsMenu uberMenu, ref Menu limitedMenu, ref Menu fullDayMenu, ref Menu afterHoursMenu)
		{
			if (!menuType.Contains(TSConstants.TwentyFourHourMenu, StringComparison.OrdinalIgnoreCase))
				return;

			var days = _menuGenerationSettings.UberEats.DaysOfWeek;

			limitedMenu = new Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", $"{MenuName} - Limited Menu" } } },
				id = "twentyFourHourLimitedMenu",
				service_availability = days.Select(day => new Service_Availability
				{
					day_of_week = day,
					time_periods = new List<Time_Periods>
					{
						new Time_Periods
						{
							start_time = "06:00",
							end_time = "11:00"
						}
					}
				}).ToList()
			};

			fullDayMenu = new Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", $"{MenuName} - Full Day Menu" } } },
				id = "fullDayMenu",
				service_availability = days.Select(day => new Service_Availability
				{
					day_of_week = day,
					time_periods = new List<Time_Periods>
					{
						new Time_Periods
						{
							start_time = "11:00",
							end_time = "23:59"
						}
					}
				}).ToList()
			};

			afterHoursMenu = new Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", $"{MenuName} - After Hours Menu" } } },
				id = "afterHoursMenu",
				service_availability = days.Select(day => new Service_Availability
				{
					day_of_week = day,
					time_periods = new List<Time_Periods>
					{
						new Time_Periods
						{
							start_time = "00:00",
							end_time = "06:00"
						}
					}
				}).ToList()
			};

			uberMenu.menus.Add(limitedMenu);
			uberMenu.menus.Add(fullDayMenu);
			uberMenu.menus.Add(afterHoursMenu);
		}

		private async void ConfigurePromoMeal(Section? section, TSComboMeals meal)
		{
			if (section?.StrippedTitle == MenuSections.UpcomingPromos.Humanize() && await _featureManager.IsEnabledAsync(section.StrippedTitle))
			{
				meal.IsPromoMeal = true;
				meal.PromoType = GetPromoType(meal);
			}
		}

		private string GetPromoType(TSComboMeals meal)
		{

			return _menuGenerationSettings.AlaCartePromo.Any(promo => RemoveMealSuffix(meal.Name).Contains(promo.Value))
					|| _menuGenerationSettings.AlaCartePromo.Any(promo =>
						RemoveMealSuffix(meal?.Name ?? string.Empty).Contains(promo.Value))
					? TSConstants.Only
					: _menuGenerationSettings.LargePromo.Any(promo => RemoveMealSuffix(meal.Name).Contains(promo.Value))
					? TSConstants.LargeMeal
					: TSConstants.MediumMeal;
		}

		private Item CreateMainItem(TSComboMeals comboMeal, string menuType)
		{
			return new Item
			{
				id = _uniqueNumberGenerator.Next().ToString(),
				title = CreateMealTitle(comboMeal),
				description = new Description().CreateDescription(comboMeal?.Description ?? string.Empty),
				image_url = GetMainItemImage(comboMeal ?? new TSComboMeals()) ?? string.Empty,
				external_data = CreateMainItemSku(comboMeal ?? new TSComboMeals()),
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(GetMainItemPrice(comboMeal?.ComboGroups ?? new List<ComboGroups>(), comboMeal))
				},
				is_breakfast = comboMeal.IsBreakfast,
				is_limited = comboMeal.IsLimitedMenuItem
			};
		}

		private static string CreateMainItemSku(TSComboMeals comboMeal)
		{
			return !comboMeal.IsPromoMeal ? comboMeal?.ComboMealId.ToString() ?? string.Empty : $"{comboMeal?.ComboMealId} - {TSConstants.Promo}";
		}

		private Title CreateMealTitle(TSComboMeals comboMeal)
		{
			return comboMeal.IsPromoMeal
				? new Title().CreateTitle($"{RemoveMealSuffix(comboMeal.Name)} {comboMeal?.PromoType}".Trim())
				: new Title().CreateTitle(comboMeal.Name);
		}

		private string GetMainItemImage(TSComboMeals comboMeal)
		{
			return comboMeal.IsPromoMeal && comboMeal?.PromoType == TSConstants.Only
				? comboMeal?.ComboGroups?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.ImageUrl ?? string.Empty
				: comboMeal?.ImageUrl ?? string.Empty;
		}

		private double GetMainItemPrice(List<ComboGroups> comboGroups, TSComboMeals comboMeal)
		{
			double price = 0;

			foreach (var group in comboMeal?.ComboGroups ?? new List<ComboGroups>())
			{
				if (group.IsMainGroup)
				{
					price += GetPrice(group?.ComboMealItems?.FirstOrDefault() ?? new ComboMealItems());

					if (comboMeal?.PromoType == TSConstants.Only)
						return price;
				}
				else
				{
					price = comboMeal switch
					{
						{ IsDipsAndSauces: true } => price + comboGroups?.LastOrDefault()?.Prices?.PriceInRandsAndCents ?? 0,
						{ IsShake: true } => price + comboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Medium))?.Prices?.PriceInRandsAndCents ?? 0,
						_ => group.IsTshirt || group.IsSocks ? price : GetDefaultPrice(price, group, comboMeal)
					};
				}

				if (comboMeal.IsGroupedMeal || comboMeal.IsOutlierItem)
					return price;
			}
			return price;
		}

		private double GetDefaultPrice(double price, ComboGroups group, TSComboMeals comboMeal)
		{
			var comboMealItems = comboMeal.PromoType == TSConstants.LargeMeal
				? group.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList()
				: group.ComboMealItems;

			var defaultItem = GetLowestDefaultItem(comboMealItems ?? new List<ComboMealItems>());

			price += GetPrice(defaultItem);

			if (defaultItem.ComboPrices is null)
			{
				price += GetPrice(group?.ComboMealItems?.FirstOrDefault() ?? new ComboMealItems(), group);
			}
			return price;
		}

		private double GetPrice(ComboMealItems item = default!, ComboGroups comboGroup = default!)
		{
			return item?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ??
				comboGroup?.Prices?.PriceInRandsAndCents ?? 0;
		}

		private List<UberEatsVariant> CreateVariants(TSComboMeals comboMeal, Price_Info mainItemPriceInfo)
		{
			var variants = new List<UberEatsVariant>();

			switch (comboMeal)
			{
				case { IsStandaloneMeal: true }:
					var standaloneStrategy = _variantStrategyFactory.GetStrategy<ISingleVariantCreationStrategy>(TSConstants.StandaloneMeal);
					variants.Add(standaloneStrategy?.Create(comboMeal, mainItemPriceInfo, _petBottle) ?? new UberEatsVariant());
					break;
				case { IsOutlierItem: true }:
				case { IsGroupedMeal: true }:
					var strategyName = comboMeal.IsOutlierItem ? TSConstants.Outlier : TSConstants.GroupedMeals;
					var outlierStrategy = _variantStrategyFactory.GetStrategy<IVariantListCreationStrategy>(strategyName);
					variants.AddRange(outlierStrategy?.Create(comboMeal, mainItemPriceInfo, _petBottle) ?? new List<UberEatsVariant>());
					break;
				case { IsPromoMeal: true }:
					var strategy = _variantStrategyFactory.GetStrategy<ISingleVariantCreationStrategy>(comboMeal.PromoType);
					variants.Add(strategy?.Create(comboMeal, mainItemPriceInfo) ?? new UberEatsVariant());
					break;
				default:
					var exclude = new HashSet<string> { TSConstants.StandaloneMeal, TSConstants.Outlier, TSConstants.GroupedMeals };
					variants.AddRange(_variantStrategyFactory
						.GetStrategies<ISingleVariantCreationStrategy>()
						.Where(s => !exclude.Contains(s.Name))
						.Select(s => s.Create(comboMeal, mainItemPriceInfo, _petBottle)).ToList());
					break;
			}

			return variants;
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
	}
}
