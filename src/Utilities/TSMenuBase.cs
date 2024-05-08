using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;
using PoS.TransactionServices.DTO;
using static Utilities.Enums;

namespace Utilities
{
	public abstract class TSMenuBase
	{
		private static SemaphoreSlim menuSempahore = new SemaphoreSlim(1, 1);

		private readonly ILogger<TSMenuBase> _logger;
		protected readonly TransactionService _transactionService;
		//private static readonly ConcurrentDictionary<string, MenuRootCategory> _cachedMenu = new ConcurrentDictionary<string, MenuRootCategory>();

		private readonly MenuGenerationSettings _menuGenerationSettings;

		public TSMenuBase(ILogger<TSMenuBase> logger, TransactionService transactionService, IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_logger = logger;
			_transactionService = transactionService;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		protected async Task<Result<TSMenu>> GetTransactionServicesMenu()
		{
			var menuSummaries = await _transactionService.GetMenuSummaries();
			var menu = await _transactionService.GetMenu(menuSummaries.Value.items[0].menuId, menuSummaries.Value.items[0].orgShortName,
				menuSummaries.Value.items[0].locRef, menuSummaries.Value.items[0].rvcRef);

			var tsMenu = new TSMenu();

			menu.Value.menuItems
					.Select(x => new { tag = x.definitions.FirstOrDefault()?.tags?.FirstOrDefault(), name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value, menuItemId = x.menuItemId })
					.Where(tag => tag.tag != null && !tag.tag.Contains("Promotions"))
					.GroupBy(x => x.tag)
					.ToList()
					.ForEach(item =>
					{
						tsMenu.Sections.Add(new Section
						{
							Title = item.Key,
							SectionItems = item.Select(x => new SectionItems
							{
								MenuItemId = x.menuItemId,
								ItemName = x.name
							}).ToList()
						});
					});

			foreach (var section in tsMenu.Sections)
			{
				if (section.Title == GetDescription(MenuSections.ColdBeverages) || section.Title == GetDescription(MenuSections.Shakes))
				{
					tsMenu.Beverages.AddRange(menu.Value.menuItems
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.FirstOrDefault() == section.Title)
											.SelectMany(x => new List<Drinks>
											{
												new Drinks
												{
													MenuItemId = x.menuItemId,
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
													Prices = x.definitions.FirstOrDefault()?.prices?.Where(x => x is not null && x.priceSequence is 3 or 4)
														.Select(price => new Prices
											            {
															Price = price.price,
															PricingTier = price.priceSequence
														})
														.ToList() ?? new List<Prices>()
											    }
											})
											.ToList());

				}
				else
				{

					menu.Value.comboMeals
								.Select(x => new { Name = x.name, MenuItemRef = x.menuItemRef, x.comboMealId, ComboGroups = x.comboGroups })
								.Where(x => section.SectionItems.Any(si => si.MenuItemId == x.MenuItemRef.ToString()))
								.ToList()
								.ForEach(meal =>
								{
									tsMenu.ComboMeals.Add(new ComboMeals
									{
										Name = menu.Value.menuItems.Where(x => x.menuItemId == meal.MenuItemRef.ToString()).Select(x => x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value).FirstOrDefault(),
										ComboGroups = meal.ComboGroups.Select(comboGroup => new ComboGroups
										{
											Name = comboGroup.name,
											ComboMealId = meal.comboMealId.ToString(),
											ComboMealItems = comboGroup.menuItems.Select(menuItem => new ComboMealItems
											{
												MenuRefId = menuItem.menuItemRef.ToString(),
												MenuItemName = menu.Value.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.name?.FirstOrDefault().Value ?? "",
												Count = menuItem.count,
												Tags = menu.Value.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions.FirstOrDefault().tags,
												IsDefault = menu.Value.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions.FirstOrDefault()?.tags?.Any(x => x.Contains("Default")) ?? false,
												Prices = menuItem.prices.Where(x => x is not null && x.priceSequence is 3 or 4).Select(price =>
													new Prices
													{
														Price = price.price,
														PricingTier = price.priceSequence
													}),
												CondimentsGroups = new CondimentsGroups
												{
													Condiments = menu.Value.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString()).definitions?.FirstOrDefault()?.condimentGroupRules?
													.Where(x => x.condimentGroupRef != 253).OrderByDescending(x => x.condimentGroupRef)
													.Select(x =>
													new Condiments
													{
														Name = menu.Value.condimentGroups
																			.Where(cg => cg.condimentGroupId == x.condimentGroupRef).Select(x => x?.consumerDescription?.FirstOrDefault().Value)?.FirstOrDefault() ?? "Waiting for update",
														CondimentGroupRefId = x?.condimentGroupRef,
														MinimumCount = x.minimumCount,
														MaximumCount = x.maximumCount,
														CondimentRefItems = menu.Value.condimentGroups
																			.FirstOrDefault(cg => cg.condimentGroupId == x.condimentGroupRef)
																			.condimentItemRefs
																			.SelectMany(cir =>
																			{
																				var ci = menu.Value.condimentItems.FirstOrDefault(ci => ci.condimentId == cir);

																				return ci.definitions
																							.Take(1)
																							.SelectMany(d => d.prices
																											.Where(x => x is not null && (x.priceSequence is 3 or 4))
																											.Select(_ => new CondimentRefItems
																											{
																												Name = ci.name.FirstOrDefault().Value,
																												CondimentId = ci.condimentId.ToString(),
																												Prices = d.prices.Where(x => x is not null && (x.priceSequence is 3 or 4))
																												.Select(price => new Prices
																												{
																													Price = price.price,
																													PricingTier = price.priceSequence
																												}).OrderBy(x => x.PricingTier)
																											}));

																			})
													}).ToList() ?? new List<Condiments>()
												},
											}).ToList()
										}),
									});
								});
				}
			}

			var mediumSidesList = new List<string>
			{
				"Med Fries",
				"Onion Rings 6 Piece",
				"Nacho Cheese Loaded Fries",
				"Peri-Peri Loaded Fries"
			};

			var largeSidesList = new List<string>
			{
				"Lrg Fries",
				"Onion Rings 9 Piece",
			};

			var familyMealsList = new List<string>
			{
				"king size combo 4",
			};

			var kidsJuniorMealsList = new List<string>
			{
				"King Jr Burger Meal",
				"King Jr Cheeseburger Meal",
				"King Jr 4pc Chicken Nugget Meal",
				"King Jr 6pc Chicken Nugget Meal",
				"King Jr Double Cheeseburger Meal",
				"King Jr Chicken Burger Meal",
				"King Jr Whopper Meal"
			};

			var kingJrDefaultItems = new List<string>
			{
				"Hamburger",
				"Cheeseburger",
				"Chicken Nuggets 4 Piece",
				"Chicken Nuggets 6 Piece",
				"Double Cheeseburger",
				"Chicken Burger",
				"Whopper Jr."
			};

			var kingBoxMealsList = new List<string>
			{
				"Peri-Peri Crispy Chicken King Box",
				"Peri-Peri Crispy Chicken Cheese King Box"
			};

			var kingSizeComboDefaultItems = new List<string>
			{
				"Whopper Jr.",
				"Whopper",
				"Cheeseburger",
				"Big King",
				"Chicken Nuggets 9 Piece",
				"Sml Fries",
				"Pepsi Max 2L"
			};

			var kingBoxDefaultItems = new List<string>
			{
				"Peri Crispy Chicken",
				"Peri Crispy Chicken Cheese"
			};

			foreach (var item in tsMenu.ComboMeals)
			{
				if (item.ComboGroups.Any())
				{
					var sides = item.ComboGroups.Where(x => x.Name == "Sides");
					var drinks = item.ComboGroups.Where(x => x.Name == "Drinks");
					var mediumDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y => y.MenuItemName.Contains("Med")));
					var largeDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y => y.MenuItemName.Contains("Lrg")));
					var mainItem = item.ComboGroups.FirstOrDefault().ComboMealItems.FirstOrDefault();
					var mealName = menu.Value.menuItems.SelectMany(x => x.definitions.Where(x => x.consumerName?.FirstOrDefault().Value == item.Name)).FirstOrDefault();

					if (familyMealsList.Contains(item?.Name?.ToLower()) || kidsJuniorMealsList.Contains(item?.Name) || kingBoxMealsList.Contains(item?.Name))
					{

						if (familyMealsList.Contains(item?.Name?.ToLower()))
						{
							item.FamilyCombos.AddRange(item.ComboGroups);
							item.FamilyCombos.ForEach(x => x.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty);
							item.FamilyCombos.ForEach(familyCombo => familyCombo.ComboMealItems.ToList().ForEach(mealItem =>
																		mealItem.IsDefault = kingSizeComboDefaultItems.Contains(mealItem.MenuItemName)));


						}

						if (kidsJuniorMealsList.Contains(item?.Name))
						{
							item.KidsJuniorMeals.AddRange(item.ComboGroups);
							item.KidsJuniorMeals.ForEach(x => x.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty);
							item.KidsJuniorMeals.ForEach(x => x.ImageUrl = mealName?.images?.FirstOrDefault()?.url);
							item.KidsJuniorMeals.FirstOrDefault()?.ComboMealItems.ToList().ForEach(mainItem =>
																									mainItem.IsDefault = kingJrDefaultItems.Contains(mainItem.MenuItemName));
						}

						if (kingBoxMealsList.Contains(item?.Name))
						{
							item.KingBoxMeals.AddRange(item.ComboGroups);
							item.KingBoxMeals.ForEach(x => x.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty);
							item.KingBoxMeals.ForEach(x => x.ImageUrl = mealName?.images?.FirstOrDefault()?.url);
							item.KingBoxMeals.FirstOrDefault()?.ComboMealItems.ToList().ForEach(kingboxBurger =>
																									kingboxBurger.IsDefault = kingBoxDefaultItems.Contains(kingboxBurger.MenuItemName));
						}
					}
					else
					{
						if (mainItem is not null)
						{
							var test = sides.Select(sides => sides.ComboMealItems.Where(side => mediumSidesList.Any(y => side.MenuItemName.Contains(y)))).SelectMany(sideItem => sideItem.Select(x => x.Tags.Any(x => x.Contains("Default"))));
							var aLaCarte = new Meal
							{
								Name = "Only",
								ALaCarte = new ALaCarte
								{
									Name = mainItem.MenuItemName,
									MenuItemId = mainItem.MenuRefId,
									Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
									ImageUrl = mealName?.images?.Select(x => x.url).FirstOrDefault(),
									CondimentGroups = mainItem.CondimentsGroups,
									Prices = mainItem.Prices.ToList()
								}

							};

							var mediumMeal = new Meal
							{
								Name = "Medium Meal",
								Id = item.ComboGroups.Select(x => x.ComboMealId).FirstOrDefault(),
								ALaCarte = new ALaCarte
								{
									Name = mainItem.MenuItemName,
									MenuItemId = mainItem.MenuRefId,
									CondimentGroups = mainItem.CondimentsGroups,
									Prices = mainItem.Prices.ToList()
								},
								Sides = sides.Select(sides => sides.ComboMealItems.Where(side => mediumSidesList.Any(y => side.MenuItemName.Contains(y)))).SelectMany(sideItem => sideItem.Select(x =>
								new Sides
								{
									GroupName = sides.FirstOrDefault().Name,
									Name = x.MenuItemName,
									MenuItemId = x.MenuRefId,
									IsDefault = x.Tags.Any(x => x.Contains("Default")),
									Prices = x.Prices.ToList()
								})).ToList(),
								Drinks = mediumDrinks.Select(x =>
								new Drinks
								{
									GroupName = drinks.FirstOrDefault().Name,
									Name = x.MenuItemName,
									MenuItemId = x.MenuRefId,
									IsDefault = x.Tags.Any(x => x.Contains("Default")),
									Prices = x.Prices.ToList()
								}).ToList()

							};

							var largeMeal = new Meal
							{
								Name = "Large Meal",
								Id = item.ComboGroups.Select(x => x.ComboMealId).FirstOrDefault(),
								ALaCarte = new ALaCarte
								{
									Name = mainItem.MenuItemName,
									MenuItemId = mainItem.MenuRefId,
									CondimentGroups = mainItem.CondimentsGroups,
									Prices = mainItem.Prices.ToList()
								},
								Sides = sides.Select(sides => sides.ComboMealItems.Where(side => largeSidesList.Any(y => side.MenuItemName.Contains(y)))).SelectMany(sideItem => sideItem.Select(x =>
								new Sides
								{
									GroupName = sides.FirstOrDefault().Name,
									Name = x.MenuItemName,
									MenuItemId = x.MenuRefId,
									IsDefault = x.Tags.Any(x => x.Contains("Default")),
									Prices = x.Prices.ToList()
								})).ToList(),
								Drinks = largeDrinks.Select(x =>
								new Drinks
								{
									GroupName = drinks.FirstOrDefault().Name,
									Name = x.MenuItemName,
									MenuItemId = x.MenuRefId,
									IsDefault = x.Tags.Any(x => x.Contains("Default")),
									Prices = x.Prices.ToList()
								}).ToList()

							};

							item.ALaCarte = aLaCarte;
							item.MediumMeal = mediumMeal;
							item.LargeMeal = largeMeal;
						}
					}
				}
			}

			return Result.Success(tsMenu);
		}
	}
}
