using System.Text.RegularExpressions;
using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.AspNetCore.Razor.Runtime.TagHelpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using Utilities.Services;
using static Utilities.Enums;

namespace Utilities
{
	public class MenuBuilder : IMenuBuilder
	{
		private readonly ILogger<MenuBuilder> _logger;
		private readonly TransactionService _transactionService;
		private readonly TSMenu _tsMenu = new();
		private MenuResponse _menuResponse = new();
		private string _rvcRef;
		private MenuGenerationSettings _menuGenerationSettings;

		public MenuBuilder(TransactionService transactionService, ILogger<MenuBuilder> logger, IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_logger = logger;
			_transactionService = transactionService;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		public async Task<Result<IMenuBuilder>> GetMenuFromTS(string locRef, string rvcRef)
		{
			_rvcRef = rvcRef;

			var menuSummaries = await GetMenuSummaries(locRef);

			var menu = await GetMenu(menuSummaries.Value);

			_menuResponse = menu.Value;

			return this;
		}

		private async Task<Result<MenuSummariesResponse>> GetMenuSummaries(string locRef)
		{
			_logger.LogInformation("Getting menu summaries. . .");
			var menuSummaries = await _transactionService.GetMenuSummaries(locRef, _rvcRef);

			if (menuSummaries.IsFailure)
			{
				_logger.LogError($"Error retrieving menu summaries: {menuSummaries.Error}");
				return Result.Failure<MenuSummariesResponse>(menuSummaries.Error);
			}

			_logger.LogInformation("Menu summaries execution complete. . .");
			return Result.Success(menuSummaries.Value);
		}

		private async Task<Result<MenuResponse>> GetMenu(MenuSummariesResponse menuSummaries)
		{
			_logger.LogInformation("Getting TS menu from api . . .");

			var menu = await _transactionService.GetMenu(menuSummaries.items[0].menuId, menuSummaries.items[0].orgShortName,
				menuSummaries.items[0].locRef, menuSummaries.items[0].rvcRef);

			if (menu.Value == null)
			{
				_logger.LogError($"Error retrieving menu from TS api: {menu.Error}");
				return Result.Failure<MenuResponse>(menu.Error);
			}

			_logger.LogInformation("Successfully retrieved TS menu from api. . .");

			return Result.Success(menu.Value);
		}

		private Func<Price, bool> GetMenuPricingSequence(string RvcRef)
		{
			return RvcRef == TSConstants.KioskRevenueCentre ?
						   p => p is not null && p.priceSequence == 1 || p?.priceSequence == 2 :
						   p => p is not null && p.priceSequence == 3 || p?.priceSequence == 4;
		}

		public IMenuBuilder PopulateMenuSections()
		{
			_logger.LogInformation("Populating TS menu sections. . .");

			_menuResponse?.menuItems
									.Select(x => new
									{
										tag = x.definitions.FirstOrDefault()?.tags?.OrderBy(x => x).FirstOrDefault(),
										x.definitions.FirstOrDefault()?.tags,
										name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value,
										x.menuItemId,
										x.definitions?.FirstOrDefault()?.prices
									})
									.Where(tag => tag.tag != null && tag?.prices?.Any() == true && tag.prices.Any(GetMenuPricingSequence(_rvcRef)) && !tag.tag.Contains(TSConstants.Default))
									.GroupBy(x => x.tag)
									.OrderBy(g => g?.Key?.Split(TSConstants.TagSplit)[1])
									.ToList()
									.ForEach(section =>
									{
										_tsMenu.Sections.Add(new Section
										{
											Title = section.Key ?? string.Empty,
											SectionItems = section.Select(item => new SectionItems
											{
												MenuItemId = item.menuItemId,
												ItemName = item.name ?? string.Empty,
												Tags = item?.tags?.OrderBy(x => x).ToList() ?? new List<string>()
											}).ToList()
										});
									});

			_logger.LogInformation("Populating of menu sections complete. . .");

			return this;
		}

		public IMenuBuilder MapMenuItemsToMenuSections()
		{
			_logger.LogInformation("Mapping menu items to sections. . .");

			foreach (var section in _tsMenu.Sections)
			{
				switch (section.StrippedTitle.DehumanizeTo<MenuSections>())
				{
					case MenuSections.Beverages:
						PopulateBeverages(section);
						break;
					case MenuSections.Desserts:
						PopulateDessert(section);
						PopulateShakes();
						break;
					default:
						PopulateCombos(section);
						break;
				};

			}
			PopulateOutlierProducts();

			_logger.LogInformation("Mapping menu items to sections complete. . .");

			return this;
		}

		private IMenuBuilder PopulateBeverages(Section section)
		{
			_tsMenu.Beverages.AddRange(_menuResponse.menuItems
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.OrderBy(x => x).FirstOrDefault() == section.Title && x.definitions.FirstOrDefault()?.prices is not null
											&& x.definitions.FirstOrDefault()?.prices.Any() == true && x.definitions.FirstOrDefault().prices.Any(GetMenuPricingSequence(_rvcRef)))
											.SelectMany(x => new List<Drinks>
											{
												new Drinks
												{
													MenuItemId = x.menuItemId,
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
													DrinkType = section.Title,
													DrinkTags = x.definitions.FirstOrDefault()?.tags ?? new List<string>(),
													Prices = x.definitions.FirstOrDefault()?.prices?.Where(GetMenuPricingSequence(_rvcRef))
														.Select(price => new Prices
														{
															Price = price.price,
															PricingTier = price.priceSequence
														})
														.ToList() ?? new List<Prices>()
												}
											})
											.ToList());

			return this;
		}

		private IMenuBuilder PopulateDessert(Section section)
		{
			_tsMenu.Desserts.AddRange(_menuResponse.menuItems
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.FirstOrDefault() == section.Title)
											.SelectMany(x => new List<Dessert>
											{
												new Dessert
												{
													MenuItemId = x.menuItemId,
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
													CondimentsGroups = new CondimentsGroups
													{
														Condiments = x?.definitions?.FirstOrDefault()?.condimentGroupRules?
														.Where(x => x.condimentGroupRef != 253 && x.condimentGroupRef != 256 && x.condimentGroupRef != 206).OrderByDescending(x => x.condimentGroupRef).Select(x =>
														new Condiments
														{
															Name = _menuResponse.condimentGroups
																				.Where(cg => cg.condimentGroupId == x.condimentGroupRef && cg.consumerDescription is not null).Select(x => x.consumerDescription.FirstOrDefault().Value).FirstOrDefault() ?? string.Empty,


															CondimentGroupRefId = x?.condimentGroupRef,
															MaximumCount = x.maximumCount,
															MinimumCount = x.minimumCount,
															CondimentRefItems = _menuResponse.condimentGroups
																				.Where(cg => cg.condimentGroupId == x.condimentGroupRef)
																				.SelectMany(cg => cg.condimentItemRefs
																				.SelectMany(cir =>
																				{
																					var ci = _menuResponse.condimentItems.FirstOrDefault(ci => ci.condimentId == cir
																					&& ci.definitions.FirstOrDefault()?.prices is not null) ?? new CondimentItem();

																					return ci.definitions
																								.Take(1)
																								.SelectMany(d => d.prices
																												.Where(GetMenuPricingSequence(_rvcRef))
																												.Select(_ => new CondimentRefItems
																												{
																													Name = ci.definitions.FirstOrDefault()?.consumerName.FirstOrDefault().Value,
																													CondimentId = ci.condimentId.ToString(),
																													Prices = d.prices.Where(GetMenuPricingSequence(_rvcRef)).Select(price => new Prices
																													{
																														Price = price.price,
																														PricingTier = price.priceSequence
																													}),
																													ImageUrl = ci.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty
																												}));

																				}))
														}).ToList() ?? new List<Condiments>()
													},
													Prices = x.definitions.FirstOrDefault()?.prices?.Where(GetMenuPricingSequence(_rvcRef))
														.Select(price => new Prices
														{
															Price = price.price,
															PricingTier = price.priceSequence
														})
														.ToList() ?? new List<Prices>(),
													Tags = x.definitions.FirstOrDefault()?.tags ?? new List<string>()
												}
											})
											.ToList());
			return this;
		}

		private IMenuBuilder PopulateShakes()
		{
			_tsMenu.Beverages.AddRange(_menuResponse.menuItems
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.Any(tag => tag.Contains("Shakes")) ?? false)
											.SelectMany(x => new List<Drinks>
											{
												new Drinks
												{
													MenuItemId = x.menuItemId,
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
													Prices = x.definitions.FirstOrDefault()?.prices?.Where(GetMenuPricingSequence(_rvcRef))
														.Select(price => new Prices
														{
															Price = price.price,
															PricingTier = price.priceSequence
														})
														.ToList() ?? new List<Prices>(),
													DrinkTags = x.definitions.FirstOrDefault()?.tags ?? new List<string>()
												}
											})
											.ToList());

			return this;
		}

		private IMenuBuilder PopulateCombos(Section section)
		{
			_menuResponse.comboMeals
							.Select(x => new { Name = x.name, MenuItemRef = x.menuItemRef, x.comboMealId, ComboGroups = x.comboGroups })
							.Where(x => section.SectionItems.Any(si => si.MenuItemId == x.MenuItemRef.ToString()))
							.ToList()
							.ForEach(meal =>
							{
								_tsMenu.ComboMeals.Add(new ComboMeals
								{
									Name = _menuResponse.menuItems.Where(x => x.menuItemId == meal.MenuItemRef.ToString())
									.Select(x => x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value).FirstOrDefault() ?? string.Empty,
									SectionTitle = section.Title,
									ComboGroups = meal.ComboGroups.Where(x => x.menuItems.Any(x => x.prices is not null && x.prices.Any(GetMenuPricingSequence(_rvcRef)))).Select(comboGroup => new ComboGroups
									{
										Name = comboGroup.name,
										ComboMealId = meal.comboMealId.ToString(),
										Count = comboGroup.count,
										IsMainGroup = comboGroup.isMainGroup,
										ComboMealItems = comboGroup.menuItems.Where(item => item.prices is not null && item.prices.Any() && item.prices.Any(GetMenuPricingSequence(_rvcRef))).Select(menuItem => new ComboMealItems
										{
											MenuRefId = menuItem.menuItemRef.ToString(),
											MenuItemName = _menuResponse.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
											Description = _menuResponse.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
											Count = menuItem.count,
											ImageUrl = _menuResponse.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url
											?? string.Empty,
											Tags = _menuResponse.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions.FirstOrDefault()?.tags ?? new List<string>(),
											ComboPrices = menuItem.prices.Where(GetMenuPricingSequence(_rvcRef)).Select(price =>
												new Prices
												{
													Price = price.price,
													PricingTier = price.priceSequence
												}),
											AlaCarteItemPrices = _menuResponse.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions[0].prices?.Where(GetMenuPricingSequence(_rvcRef)).Select(price =>
												new Prices
												{
													Price = price.price,
													PricingTier = price.priceSequence
												}) ?? new List<Prices>(),

											CondimentsGroups = new CondimentsGroups
											{
												Condiments = _menuResponse.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions?.FirstOrDefault()?.condimentGroupRules?
												.Where(x => x.condimentGroupRef != 253 && x.condimentGroupRef != 256 && x.condimentGroupRef != 206).OrderByDescending(x => x.condimentGroupRef).Select(x =>
												new Condiments
												{
													Name = _menuResponse.condimentGroups
																		.Where(cg => cg.condimentGroupId == x.condimentGroupRef && cg.consumerDescription is not null).Select(x => x.consumerDescription.FirstOrDefault().Value).FirstOrDefault() ?? string.Empty,


													CondimentGroupRefId = x?.condimentGroupRef,
													MaximumCount = x.maximumCount,
													MinimumCount = x.minimumCount,
													CondimentRefItems = _menuResponse.condimentGroups
																		.Where(cg => cg.condimentGroupId == x.condimentGroupRef)
																		.SelectMany(cg => cg.condimentItemRefs
																		.SelectMany(cir =>
																		{
																			var ci = _menuResponse.condimentItems.FirstOrDefault(ci => ci.condimentId == cir
																			&& ci.definitions.FirstOrDefault()?.prices is not null) ?? new CondimentItem();

																			return ci.definitions
																						.Take(1)
																						.SelectMany(d => d.prices
																										.Where(GetMenuPricingSequence(_rvcRef))
																										.Select(_ => new CondimentRefItems
																										{
																											Name = ci.definitions.FirstOrDefault()?.consumerName.FirstOrDefault().Value,
																											CondimentId = ci.condimentId.ToString(),
																											Prices = d.prices.Where(GetMenuPricingSequence(_rvcRef)).Select(price => new Prices
																											{
																												Price = price.price,
																												PricingTier = price.priceSequence
																											}),
																											ImageUrl = ci.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty
																										}));

																		}))
												}).ToList() ?? new List<Condiments>()
											},
										}).ToList()
									})
								});
							});

			return this;
		}

		private IMenuBuilder PopulateOutlierProducts()
		{
			_tsMenu.OutlierProducts.AddRange(_menuResponse.menuItems
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.FirstOrDefault()?.Contains(MenuSections.SidesAndDips.Humanize()) == true
											&& x.definitions.Any(x => x.tags.Any(y => y.Contains(TSConstants.Default) || y.Contains(TSConstants.LoadedFries)) == true))
											.SelectMany(x => new List<Meal>
											{
												new Meal
												{
													Name = x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													ALaCarte =  new ALaCarte {
													MenuItemId = x.menuItemId,
													Name = x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions?.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
													CondimentGroups = new CondimentsGroups
													{
														Condiments = new List<Condiments>(),
													},
													Prices = x.definitions?.FirstOrDefault()?.prices?.Where(GetMenuPricingSequence(_rvcRef))
														.Select(price => new Prices
														{
															Price = price.price,
															PricingTier = price.priceSequence
														})
														.ToList() ?? new List<Prices>()
													}
												}
											})
											.ToList());
			return this;
		}


		public IMenuBuilder PopulateComboMeals()
		{
			_logger.LogInformation("Populating TS menu. . .");

			Parallel.ForEach(_tsMenu.ComboMeals, item =>
			{
				// Declare reusable values
				var title = CleanSectionTitle(item.SectionTitle);
				var mealDefinition = GetMealDefinition(item);

				if (_menuGenerationSettings.UnconventionalMeals.Any(title.Contains) || _menuGenerationSettings.UnconventionalMeals.Any(meal => meal == item.Name))
				{
					SetDefaultItems(item, mealDefinition, title);
				}
				else
				{
					item.ALaCarte = CreateComboMeals(TSConstants.Only, mealDefinition, item);
					item.MediumMeal = CreateComboMeals(TSConstants.MediumMeal, mealDefinition, item);
					item.LargeMeal = CreateComboMeals(TSConstants.LargeMeal, mealDefinition, item);
				}
			});

			_logger.LogInformation("Populating of menu complete. . .");
			return this;
		}

		private List<ComboGroups> GetComboMealSidesOrDrinks(ComboMeals comboMeal, string groupName) =>
			comboMeal.ComboGroups.Where(group => group.Name == groupName).ToList();

		private List<ComboMealItems> FilterDrinks(List<ComboGroups> comboGroup, string drinkSize) =>
			comboGroup.SelectMany(group => group.ComboMealItems
			.Where(item => !item.MenuItemName.Contains(drinkSize) 
			&& item.Tags.Count() > 1)).ToList();

		private bool IncludeHotBeverages(List<string> tags)
		{
			return _rvcRef == TSConstants.UberEatsRevenueCentre
				? !tags.Contains(TSConstants.HotBeverages)
				: tags.Contains(TSConstants.HotBeverages);
		}

		private Definition GetMealDefinition(ComboMeals comboMeal) =>
			_menuResponse.menuItems.SelectMany(menuItem => menuItem.definitions.Where(def => def.consumerName?.FirstOrDefault().Value == comboMeal.Name))
					.FirstOrDefault() ?? new Definition();

		private string CleanSectionTitle(string sectionTitle) => Regex.Replace(sectionTitle, @"[\d-]+", "").Trim();


		private void SetDefaultItems(ComboMeals comboMeals, Definition mealDefinition, string section)
		{
			comboMeals.UnconventionalMeals.AddRange(comboMeals.ComboGroups);
			Parallel.ForEach(comboMeals.UnconventionalMeals, meal =>
			{
				meal.Description = mealDefinition?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
				meal.ImageUrl = mealDefinition?.images?.FirstOrDefault()?.url ?? string.Empty;

				Parallel.ForEach(meal.ComboMealItems, comboMealItem =>
				{
					comboMealItem.IsDefault = MealDefaultItems(section.DehumanizeTo<MenuSections>()).Any(defaultItem =>
							defaultItem.Contains(comboMealItem.MenuItemName)) ||
							IsLowestDefaultItem(meal.ComboMealItems, comboMealItem);
				});
			});
		}

		private List<string> MealDefaultItems(MenuSections section)
		{
			return section switch
			{
				MenuSections.FamilyMeals => _menuGenerationSettings.KingSizeComboDefaultItems,
				MenuSections.KidsJuniorMeals => _menuGenerationSettings.KingJrDefaultItems,
				_ => new List<string>()
			};
		}


		private bool IsLowestDefaultItem(IEnumerable<ComboMealItems> comboMealItems, ComboMealItems comboMealItem)
		{
			var lowestTag = comboMealItems.Select(item => item)
				.Where(item => item.Tags is not null && item.Tags.Any(tag => tag.StartsWith(TSConstants.Default)))
				.Select(item => item.Tags.FirstOrDefault(tag => tag.StartsWith(TSConstants.Default))).FirstOrDefault();

			return !string.IsNullOrEmpty(lowestTag) && comboMealItem.Tags is not null && comboMealItem.Tags.Any(tag => tag.Contains(lowestTag));
		}

		private Meal CreateComboMeals(string variantName, Definition mealDefinition, ComboMeals comboMeal)
		{
			var sides = GetComboMealSidesOrDrinks(comboMeal, TSConstants.Sides);
			var drinks = GetComboMealSidesOrDrinks(comboMeal, TSConstants.Drinks);
			var mainItem = comboMeal.ComboGroups.FirstOrDefault()?.ComboMealItems.FirstOrDefault();

			if (!sides.Any() && sides is null)
				return new Meal();

			return new Meal
			{
				Name = variantName,
				Id = comboMeal?.ComboGroups.FirstOrDefault()?.ComboMealId,
				ALaCarte = new ALaCarte
				{
					Name = mainItem.MenuItemName,
					MenuItemId = mainItem.MenuRefId,
					CondimentGroups = mainItem.CondimentsGroups,
					Prices = mainItem.ComboPrices.ToList(),
					ImageUrl = mealDefinition?.images?.FirstOrDefault()?.url ?? string.Empty,
				},
				Sides = sides.Any() && sides is not null ? sides.SelectMany(side => side.ComboMealItems.Where(sideItem => GetVariantSides(variantName).Contains(sideItem.MenuItemName)))
							 .Select(sideItem => new Sides
							 {
								 GroupName = sides.First().Name,
								 Name = sideItem.MenuItemName,
								 MenuItemId = sideItem.MenuRefId,
								 Prices = sideItem.ComboPrices.ToList(),
								 ImageUrl = sideItem.ImageUrl,
								 IsDefault = sideItem.Tags?.Any(tag => tag.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? false
							 }).ToList() : new List<Sides>(),
				Drinks = drinks.Any() && drinks is not null ? FilterDrinks(drinks, GetDrinkSize(variantName)).Select(drink => new Drinks
				{
					GroupName = drinks.First().Name,
					Name = drink.MenuItemName,
					MenuItemId = drink.MenuRefId,
					Prices = drink.ComboPrices.ToList(),
					ImageUrl = drink.ImageUrl,
					IsDefault = drink.Tags?.Any(tag => tag.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? false,
					DrinkType = drink.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? MenuSections.HotBeverages.Humanize(),
					DrinkTags = drink.Tags ?? new List<string>()
				}).ToList() : new List<Drinks>()
			};
		}

		private List<string> GetVariantSides(string variant)
		{
			return variant switch
			{
				TSConstants.MediumMeal => _menuGenerationSettings.MediumSides,
				TSConstants.LargeMeal => _menuGenerationSettings.LargeSides,
				_ => new List<string>()
			};
		}

		private string GetDrinkSize(string variantName)
		{
			return variantName switch
			{
				TSConstants.MediumMeal => TSConstants.Large,
				TSConstants.LargeMeal => TSConstants.Medium,
				_=> string.Empty
			};
		}

		public TSMenu Build() => _tsMenu;
	}
}
