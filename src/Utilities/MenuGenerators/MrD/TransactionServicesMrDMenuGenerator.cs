using System.Collections.Concurrent;
using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MrD;
using MrD.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.TransactionServices;
using PoS.TransactionServices.DTO;
using TransactionServices;
using Utilities.Interfaces;
using Utilities.MenuBase;
using Utilities.Models;
using static Utilities.Enums;
using AddOnReference = MrD.Menu.AddOnReference;
using Availability = MrD.Menu.Availability;
using Item = MrD.Menu.Item;
using Section = MrD.Menu.Section;

namespace Utilities.MenuGenerators.MrD
{
	public class TransactionServicesMrDMenuGenerator : TSMenuBase
	{
		private readonly MrDRSSPService _mrdService;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly IMenuGeneratorBuilder _menuGeneratorBuilder;
		private readonly IVariantStrategyFactory _variantStrategyFactory;
		private readonly IMrDVariantBuilder _mrDVariantBuilder;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private bool _noShakes;
		private bool _petBottle;

		private MrDMenu _mrdMenu = new MrDMenu();


		public TransactionServicesMrDMenuGenerator(ILogger<TransactionServicesMrDMenuGenerator> logger, TransactionService transactionService, MrDRSSPService mrdService, IOptions<MenuGenerationSettings> menuGenerationSettings,
			ITSMenuBuilder menuBuilder, IMenuGeneratorBuilder menuGeneratorBuilder, IVariantStrategyFactory variantStrategyFactory,
			IMrDVariantBuilder mrDVariantBuilder) : base(logger, transactionService, menuBuilder, menuGeneratorBuilder)
		{
			_mrdService = mrdService;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_logger = logger;
			_menuGeneratorBuilder = menuGeneratorBuilder;
			_variantStrategyFactory = variantStrategyFactory;
			_mrDVariantBuilder = mrDVariantBuilder;
		}

		public async Task MenuGenerator()
		{
			var menuResponseList = new List<MenuResponseModel>();
			var cachedMenuStoreIds = new ConcurrentDictionary<string, Result<bool>>();
			var tasks = new List<Task>();

			foreach (var detail in _menuGenerationSettings.MrD.TSMenuDetail)
			{
				await ProcessMenuDetail(cachedMenuStoreIds, detail, menuResponseList);
			}

			_logger.LogInformation(JsonConvert.SerializeObject(menuResponseList));

		}

		public async Task ProcessMenuDetail(ConcurrentDictionary<string, Result<bool>> cachedMenuStoreIds, TSMenuDetail detail, List<MenuResponseModel> menuResponseList)
		{
			if (!cachedMenuStoreIds.ContainsKey(detail.StoreId))
			{
				var tsMenu = await GetMenuAsync(detail.StoreId, TSConstants.MrDRevenueCentre);

				if (tsMenu.IsFailure)
				{
					_logger.LogError($"Error getting menu from TS for store {detail.StoreId}: {tsMenu.Error}");
					menuResponseList.Add(new MenuResponseModel
					{
						MenuType = detail.MenuType,
						Error = tsMenu.Error
					});
					return;
				}

				cachedMenuStoreIds.TryAdd(detail.StoreId, tsMenu.IsSuccess);
			}

			_mrdMenu = new MrDMenu();
			IsHalaalMenu(detail.MenuType);
			_noShakes = IncludeShakes(detail.MenuType);
			_petBottle = IsPetBottleStore(detail.MenuType);
			var customBuiltMenu = BuildMenuAsync(detail.StoreId, TSConstants.MrDRevenueCentre);

			var menu = PopulateMrDMenu(customBuiltMenu, detail.MenuType);
			await UploadMenu(menu, menuResponseList);
		}

		private async Task<List<MenuResponseModel>> UploadMenu(MrDMenu menu, List<MenuResponseModel> menuResponseList)
		{
			var menujson = JsonConvert.SerializeObject(menu);
			var menuResult = await _mrdService.UploadMenu(menu).ConfigureAwait(false);
			if (!menuResult.IsSuccess)
			{
				menuResponseList.Add(new MenuResponseModel
				{
					MenuType = menu.menu_type,
					Error = menuResult.Error
				});
			}
			else
			{
				menuResponseList.Add(new MenuResponseModel
				{
					MenuType = menu.menu_type,
					MenuId = menuResult.Value.ToString()
				});
				_logger.LogInformation($"MrD Menu type: {menu.menu_type} id:{menuResult.Value} NoShakes:{_noShakes} uploaded");
			}
			var jsonMenuResponse = JsonConvert.SerializeObject(menuResponseList);
			return menuResponseList;
		}

		private MrDMenu PopulateMrDMenu(TSMenu tsMenu, string menuType)
		{

			_mrdMenu.name = $"{MenuName} - {menuType}";
			_mrdMenu.menu_type = menuType;

			var featuredItems = new Dictionary<int, string>();
			var addonSectionCreated = false;
			var addons = new List<AddOnReference>();

			tsMenu = _menuGeneratorBuilder
				.InjectPopulatedMenu(tsMenu)
				.ConfigureEspressoBeverages(TSConstants.MrDRevenueCentre)
				.BuildMenu();

			var menuSections = GetMenuSections(menuType, tsMenu);

			foreach (var section in menuSections)
			{
				var sectionId = _uniqueNumberGenerator.Next();
				var timeCategoryIds = new List<int>();
				var timeCategoryId = _uniqueNumberGenerator.Next();

				timeCategoryIds.Add(timeCategoryId);

				var menuSection = new Section()
				{
					name = section.StrippedTitle,
					sku = sectionId.ToString(),
					visible = true,
					availability = GetMenuSectionAvailibility(section, menuType, timeCategoryIds)
				};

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
					var id = _uniqueNumberGenerator.Next();

					FeaturedItemCheck(RemoveMealSuffix(meal.Name), id, featuredItems);
					ConfigureStandardComboAddons(ref addonSectionCreated, addons, meal);

					menuSection.items.Add(new Item
					{
						name = meal.Name.EndsWith("Meal") && !meal.IsStandaloneMeal ? RemoveMealSuffix(meal.Name) : meal.Name,
						id = id,
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = meal.ImageUrl,
						visible = true,
						description = meal.Description,
						variants = PopulateMealVariants(meal, addons),
						section_name = section.IsLimitedMenu ? meal.Tags.FirstOrDefault(tag => tag.StartsWith("01"))?.Split("-")[2].Trim() : string.Empty
					});
				}

				if (!menuType.Contains(TSConstants.FullMenuType, StringComparison.OrdinalIgnoreCase))
					SetTimeCategoryiesForMenuSections(section, timeCategoryId);

				AddMenuSection(menuSection);
			}

			return _mrdMenu;
		}

		private Availability GetMenuSectionAvailibility(PoS.TransactionServices.DTO.Section section, string menuType, List<int> timeCategoryIds)
		{
			switch (section, menuType)
			{
				case ({ IsBreakfast: true } or { IsLimitedMenu: true }, _):
					return new Availability
					{
						time_category_ids = timeCategoryIds,
						status = "visible",
						description = "Available during breakfast hours"
					};
				case (_, var mt) when mt.Contains(TSConstants.FullMenuType, StringComparison.OrdinalIgnoreCase):
					return new Availability();
				default:
					return new Availability
					{
						time_category_ids = timeCategoryIds,
						status = "visible",
						description = "Available after breakfast hours"
					};
			}
		}

		private void SetTimeCategoryiesForMenuSections(PoS.TransactionServices.DTO.Section menuSection, int timeCategoryId)
		{
			if (menuSection.IsBreakfast || menuSection.IsLimitedMenu)
			{
				var timeCategory = new Time_Categories
				{
					id = timeCategoryId,
					description = "Items available during breakfast hours",
					name = "Limited Menu",
					applicable_times = new List<Applicable_Times>
						{
							new Applicable_Times
							{
								start = new Start { hour = _menuGenerationSettings.MrD.LtdMenuStartHour, minute =  _menuGenerationSettings.MrD.LtdMenuStartMinute},
								end = new End { hour = _menuGenerationSettings.MrD.LtdMenuEndHour, minute = _menuGenerationSettings.MrD.LtdMenuEndMinute },
								recurrance_rule = _menuGenerationSettings.MrD.RecurrenceRule
							}
						}
				};
				_mrdMenu.time_categories.Add(timeCategory);
			}
			else
			{
				var timeCategory = new Time_Categories
				{
					id = timeCategoryId,
					description = "Items available after breakfast hours",
					name = "Full Menu",
					applicable_times = new List<Applicable_Times>
						{
							new Applicable_Times
							{
								start = new Start { hour = _menuGenerationSettings.MrD.FullMenuStartHour, minute = _menuGenerationSettings.MrD.FullMenuStartMinute },
								end = new End { hour = _menuGenerationSettings.MrD.FullMenuEndHour, minute = _menuGenerationSettings.MrD.FullMenuEndMinute },
								recurrance_rule = _menuGenerationSettings.MrD.RecurrenceRule
							}
						}
				};
				_mrdMenu.time_categories.Add(timeCategory);
			}
		}

		private void ConfigureStandardComboAddons(ref bool addonSectionCreated, List<AddOnReference> addons, TSComboMeals? meal)
		{
			if (meal.IsStandardCombo)
			{
				var sides = meal?.ComboGroups.FirstOrDefault(grp => grp.Name.Contains(TSConstants.Sides))
				?? new ComboGroups();

				_mrDVariantBuilder
					.ConfigureAddons(
						sides,
						TSConstants.MediumMeal,
						ref addonSectionCreated,
						addons,
						_mrdMenu,
						meal?.IsStandardCombo ?? false);
			}
		}

		private List<MrDVariant> PopulateMealVariants(TSComboMeals comboMeal, List<AddOnReference> addons)
		{
			var variants = new List<MrDVariant>();

			switch (comboMeal)
			{
				case { IsStandaloneMeal: true }:
					var standaloneStrategy = _variantStrategyFactory.GetStrategy<ISingleVariantCreationStrategy>(TSConstants.StandaloneMeal);
					variants.Add(standaloneStrategy?.Create(comboMeal, addons, _mrdMenu, _petBottle) ?? new MrDVariant());
					break;
				case { IsOutlierItem: true }:
				case { IsGroupedMeal: true }:
					var strategyName = comboMeal.IsOutlierItem ? TSConstants.Outlier : TSConstants.GroupedMeals;
					var outlierStrategy = _variantStrategyFactory.GetStrategy<IVariantListCreationStrategy>(strategyName);
					variants.AddRange(outlierStrategy?.Create(comboMeal, addons, _mrdMenu, _petBottle) ?? new List<MrDVariant>());
					break;
				default:
					var exclude = new HashSet<string> { TSConstants.StandaloneMeal, TSConstants.Outlier, TSConstants.GroupedMeals };
					variants.AddRange(_variantStrategyFactory
						.GetStrategies<ISingleVariantCreationStrategy>()
						.Where(s => !exclude.Contains(s.Name))
						.Select(s => s.Create(comboMeal, addons, _mrdMenu, _petBottle)));
					break;
			}

			return variants;
		}

		private void FeaturedItemCheck(string itemName, int id, Dictionary<int, string> featuredItems)
		{

			if (_menuGenerationSettings.MrD.FeaturedItems.Any(item => item == itemName.Replace("Meal", "").Trim()))
			{
				featuredItems.Add(id, itemName.Replace("Meal", "").Trim());

				_mrdMenu.featured_items = new Featured_Items[]
				{
					new Featured_Items
					{
						type = "featured_item",
						items = featuredItems
							.OrderBy(item =>
								{
									var index = _menuGenerationSettings.MrD.FeaturedItems.IndexOf(item.Value);
									return index == -1 ? int.MaxValue : index;
								})
							.Select(x => x.Key)
							.ToList()
					}
				};
			}
		}


		private void AddMenuSection(Section menuSection)
		{
			if (menuSection.name == MenuSections.Limited.Humanize())
			{
				var newLimitedMenuSections = menuSection.items.GroupBy(item => item.section_name);

				foreach (var limitedMenuSection in newLimitedMenuSections)
				{
					_mrdMenu.sections.Add(new Section
					{
						id = _uniqueNumberGenerator.Next(),
						name = limitedMenuSection.Key,
						sku = _uniqueNumberGenerator.Next().ToString(),
						visible = true,
						availability = menuSection.availability,
						items = limitedMenuSection.ToList()
					});
				}
			}
			else
			{
				if (menuSection.items.Any())
				{
					_mrdMenu.sections.Add(menuSection);
					_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}
			}
		}
	}
}
