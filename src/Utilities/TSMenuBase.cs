using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;
using PoS.TransactionServices.DTO;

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
					.Select(x => new { tag = x.definitions.FirstOrDefault()?.tags?.FirstOrDefault(), name = x.name.FirstOrDefault().Value }) // Project the first tag
					.Where(tag => tag.tag != null)
					.GroupBy(x => x.tag)
					.ToList()
					.ForEach(item =>
					{
						tsMenu.Section.Add(new Section
						{
							Title = item.Key,
							ItemNames = item.Select(x => x.name).ToList()
						});
					});

			menu.Value.comboMeals
						.Select(x => new { Name = x.name, MenuItemRef = x.menuItemRef, ComboGroups = x.comboGroups})
						.ToList()
						.ForEach(meal =>
						{
							tsMenu.ComboMeals.Add(new ComboMeals
							{
								Name = meal.Name,
								ComboGroups = meal.ComboGroups.Select(comboGroup => new ComboGroups
								{
									Name = comboGroup.name,
									ComboMealItems = comboGroup.menuItems.Select(menuItem => new ComboMealItems
									{
										MenuRefId = menuItem.menuItemRef,
										MenuItemName = menu.Value.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.name?.FirstOrDefault().Value ?? "",
										Count = menuItem.count,
										Prices = menuItem.prices.Select(price =>
											new Prices
											{
												Price = price.price,
												PricingTier = price.priceSequence
											}),

										CondimentsGroups = new CondimentsGroups
										{
											//Id = menu.Value.condimentGroups.Where(x => x.condimentGroupId == menuItem.definitions?.FirstOrDefault().condimentGroupRules?.Select(y => y.condimentGroupRef)),
											Condiments = menu.Value.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString()).definitions?.FirstOrDefault()?.condimentGroupRules?.Select(x =>
											new Condiments
											{
												CondimentGroupRefId = x?.condimentGroupRef,
												CondimentGroupRefName = menu.Value.condimentGroups
																		.Where(cg => cg.condimentGroupId == x?.condimentGroupRef)?.FirstOrDefault()?.name.FirstOrDefault().Value ?? "",
												CondimentRefItems = menu.Value.condimentGroups
																	.Where(cg => cg.condimentGroupId == x.condimentGroupRef)
																	.SelectMany(cg => cg.condimentItemRefs
																	.Select(cir =>
																	{
																		var ci = menu.Value.condimentItems.FirstOrDefault(ci => ci.condimentId == cir);
																		return new CondimentRefItems
																		{
																			Name = ci.name.FirstOrDefault().Value,
																			Id = ci.condimentId.ToString(),
																			Prices = ci.definitions.FirstOrDefault().prices.Select(price =>
																			new Prices
																			{
																				Price = price.price,
																				PricingTier = price.priceSequence
																			}) ?? new List<Prices>()
																		};
																	})) ?? new List<CondimentRefItems>()
											}).ToList() ?? new List<Condiments>()
										},
									}).ToList()
								})
							});
						});

			var mediumSidesList = new List<string>
			{
				"Med Fries",
				"Onion Rings 6 Piece",
				"Nacho Cheese Loaded Fries",
				"Bacon Loaded Fries",
				"Peri-Peri Loaded Fries"
			};

			var largeSidesList = new List<string>
			{
				"Lrg Fries",
				"Onion Rings 9 Piece",
				"Nacho Cheese Loaded Fries",
				"Bacon Loaded Fries",
				"Peri-Peri Loaded Fries"
			};

			var smallSidesList = new List<string>
			{
				"Sml Fries",
				"Small Fries"
			};

			var familyMealsList = new List<string>
			{
				"king size cmb 4",
				"king size cmb 5"
			};

			foreach (var item in tsMenu.ComboMeals)
			{
				if (item.ComboGroups.Any())
				{
					var sides = item.ComboGroups.Where(x => x.Name == "Sides").Select(x => x.ComboMealItems).ToList();
					var drinks = item.ComboGroups.Where(x => x.Name == "Drinks").Select(x => x.ComboMealItems).ToList();
					var smallDrinks = drinks.SelectMany(x => x.Where(y => y.MenuItemName.Contains("Sml")));
					var mediumDrinks = drinks.SelectMany(x => x.Where(y => y.MenuItemName.Contains("Med")));
					var largeDrinks = drinks.SelectMany(x => x.Where(y => y.MenuItemName.Contains("Lrg")));
					var burger = item.ComboGroups.FirstOrDefault().ComboMealItems.FirstOrDefault();
					var description = menu.Value.menuItems.Select(x => x.definitions.Where(x => x.name.FirstOrDefault().Value == item.Name).Select(x => x.consumerAdvisoryText.FirstOrDefault().Value)).FirstOrDefault();

					if (burger is not null)
					{
						var aLaCarte = new Meal
						{
							Name = "Sandwich Only",
							ALaCarte = new ALaCarte
							{
								Name = burger.MenuItemName,
								Condiments = burger.CondimentsGroups,
								Prices = burger.Prices.ToList(),
								MenuItemRefId = burger.MenuRefId.ToString()
							}

						};

						var mediumMeal = new Meal
						{
							Name = "Medium Meal",
							ALaCarte = new ALaCarte
							{
								Name = burger.MenuItemName,
								Condiments = burger.CondimentsGroups,
								Prices = burger.Prices.ToList(),
								MenuItemRefId = burger.MenuRefId.ToString()
							},
							Sides = sides.Select(sides => sides.Where(side => mediumSidesList.Any(y => side.MenuItemName.Contains(y)))).SelectMany(sideItem => sideItem.Select(x =>
							new Sides
							{
								Name = x.MenuItemName,
								Prices = x.Prices.ToList()
							})).ToList(),
							Drinks = mediumDrinks.Select(x =>
							new Drinks
							{
								Name = x.MenuItemName,
								Prices = x.Prices.ToList()
							}).ToList()

						};

						var largeMeal = new Meal
						{
							Name = "Large Meal",
							ALaCarte = new ALaCarte
							{
								Name = burger.MenuItemName,
								Condiments = burger.CondimentsGroups,
								Prices = burger.Prices.ToList(),
								MenuItemRefId = burger.MenuRefId.ToString()
							},
							Sides = sides.Select(sides => sides.Where(side => largeSidesList.Any(y => side.MenuItemName.Contains(y)))).SelectMany(sideItem => sideItem.Select(x =>
							new Sides
							{
								Name = x.MenuItemName,
								Prices = x.Prices.ToList()
							})).ToList(),
							Drinks = largeDrinks.Select(x =>
							new Drinks
							{
								Name = x.MenuItemName,
								Prices = x.Prices.ToList()
							}).ToList()

						};

						var smallMeal = new Meal
						{
							Name = "Small Meal",
							ALaCarte = new ALaCarte
							{
								Name = burger.MenuItemName,
								Condiments = burger.CondimentsGroups,
								Prices = burger.Prices.ToList()
							},
							Sides = sides.Select(sides => sides.Where(side => smallSidesList.Any(y => side.MenuItemName.Contains(y)))).SelectMany(sideItem => sideItem.Select(x =>
							new Sides
							{
								Name = x.MenuItemName,
								Prices = x.Prices.ToList()
							})).ToList(),
							Drinks = smallDrinks.Select(x =>
							new Drinks
							{
								Name = x.MenuItemName,
								Prices = x.Prices.ToList()
							}).ToList()

						};

						item.ALaCarte = aLaCarte;
						item.SmallMeal = smallMeal;
						item.MediumMeal = mediumMeal;
						item.LargeMeal = largeMeal;
						if (familyMealsList.Contains(item.Name.ToLower()))
						{
							item.FamilyCombos.AddRange(item.ComboGroups);
						}
					}
				}
			}

			foreach (var section in tsMenu.Section)
			{
				var groupedComboMeals = tsMenu.ComboMeals
						.Where(x => section.ItemNames.Contains(x.Name))
						.SelectMany(x => new[] { x.ALaCarte, x.MediumMeal, x.LargeMeal },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);
			}
			var kiddies = tsMenu.ComboMeals.Where(x => x.Name == "Burger Meal King Jr");
			return Result.Success(tsMenu);
		}
	}
}
