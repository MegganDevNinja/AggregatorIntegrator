using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MrD.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using Section = PoS.TransactionServices.DTO.Section;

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

			//var jsonObject = JsonConvert.SerializeObject(menu);
			//var filePath = @"C:\Users\stefan\Desktop\MenuGeneratorOutput\output_TS.txt";
			//System.IO.File.WriteAllText(filePath, jsonObject);

			var sections = new List<string>
			{
				"Whoppers",
				//"Beef Burgers",
				//"Family Meals",
				"King's Chicken",
				//"Kids Junior Meals"
			};

			var tsMenu = new TSMenu();



			menu.Value.menuItems
					.Select(x => new { tag = x.definitions.FirstOrDefault()?.tags?.FirstOrDefault(), name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value })
					.Where(tag => tag.tag != null && sections.Any(x => tag.tag.Contains(x)))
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
						.Select(x => new { Name = x.name, MenuItemRef = x.menuItemRef, x.comboMealId, ComboGroups = x.comboGroups })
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
										Prices = menuItem.prices.Select(price =>
											new Prices
											{
												Price = price.price,
												PricingTier = price.priceSequence
											}),

										CondimentsGroups = new CondimentsGroups
										{
											Condiments = menu.Value.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString()).definitions?.FirstOrDefault()?.condimentGroupRules?
											.Where(x => x.condimentGroupRef == 251 || x.condimentGroupRef == 252 || x.condimentGroupRef == 202 || x.condimentGroupRef == 201).Select(x =>
											new Condiments
											{
												Name = menu.Value.condimentGroups
																	.Where(cg => cg.condimentGroupId == x.condimentGroupRef).Select(x => x.name.FirstOrDefault().Value).FirstOrDefault() ?? string.Empty,
												CondimentGroupRefId = x?.condimentGroupRef,
												CondimentGroupRefName = menu.Value.condimentGroups
																		.Where(cg => cg.condimentGroupId == x?.condimentGroupRef)?.FirstOrDefault()?.name.FirstOrDefault().Value ?? "",
												CondimentRefItems = menu.Value.condimentGroups
																	.Where(cg => cg.condimentGroupId == x.condimentGroupRef)
																	.SelectMany(cg => cg.condimentItemRefs
																	.SelectMany(cir =>
																	{
																		var ci = menu.Value.condimentItems.FirstOrDefault(ci => ci.condimentId == cir);

																		var test = ci.definitions
																					.Take(1) // Take the first definition, equivalent to FirstOrDefault but more suitable here
																					.SelectMany(d => d.prices
																						.Where(x => x is not null && (x.priceSequence is 3 or 4)) // Pattern matching with 'is'
																																				  //.DefaultIfEmpty() // Skip if enumeration yields no results
																						.Select(_ => new CondimentRefItems
																						{
																							Name = ci.name.FirstOrDefault().Value,
																							CondimentId = ci.condimentId.ToString(),
																							Prices = d.prices.Where(x => x is not null && (x.priceSequence is 3 or 4)).Select(price => new Prices
																							{
																								Price = price.price,
																								PricingTier = price.priceSequence
																							}) // Ensuring a list is always created
																						}));

																		return test;

																	})).ToList()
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

			var kingBoxMealsList = new List<string>
			{
				"Peri-Peri Crispy Chicken Cheese King Box",
				"Peri-Peri Crispy Chicken King Box"
			};


			foreach (var item in tsMenu.ComboMeals)
			{
				if (item.ComboGroups.Any())
				{
					var sides = item.ComboGroups.Where(x => x.Name == "Sides");
					var drinks = item.ComboGroups.Where(x => x.Name == "Drinks");
					var smallDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y => y.MenuItemName.Contains("Sml")));
					var mediumDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y => y.MenuItemName.Contains("Med")));
					var largeDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y => y.MenuItemName.Contains("Lrg")));
					var burger = item.ComboGroups.FirstOrDefault().ComboMealItems.FirstOrDefault();
					var mealName = menu.Value.menuItems.SelectMany(x => x.definitions.Where(x => x.consumerName?.FirstOrDefault().Value == item.Name)).FirstOrDefault();

					if (burger is not null)
					{
						var aLaCarte = new Meal
						{
							Name = "Only",
							ALaCarte = new ALaCarte
							{
								Name = burger.MenuItemName,
								MenuItemId = burger.MenuRefId,
								Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
								ImageUrl = mealName?.images?.Select(x => x.url).FirstOrDefault(),
								CondimentGroups = burger.CondimentsGroups,
								Prices = burger.Prices.ToList()
							}

						};

						var mediumMeal = new Meal
						{
							Name = "Medium Meal",
							Id = item.ComboGroups.Select(x => x.ComboMealId).FirstOrDefault(),
							ALaCarte = new ALaCarte
							{
								Name = burger.MenuItemName,
								MenuItemId = burger.MenuRefId,
								CondimentGroups = burger.CondimentsGroups,
								Prices = burger.Prices.ToList()
							},
							Sides = sides.Select(sides => sides.ComboMealItems.Where(side => mediumSidesList.Any(y => side.MenuItemName.Contains(y)))).SelectMany(sideItem => sideItem.Select(x =>
							new Sides
							{
								GroupName = sides.FirstOrDefault().Name,
								Name = x.MenuItemName,
								MenuItemId = x.MenuRefId,
								Prices = x.Prices.ToList()
							})).ToList(),
							Drinks = mediumDrinks.Select(x =>
							new Drinks
							{
								GroupName = drinks.FirstOrDefault().Name,
								Name = x.MenuItemName,
								MenuItemId = x.MenuRefId,
								Prices = x.Prices.ToList()
							}).ToList()

						};

						var largeMeal = new Meal
						{
							Name = "Large Meal",
							Id = item.ComboGroups.Select(x => x.ComboMealId).FirstOrDefault(),
							ALaCarte = new ALaCarte
							{
								Name = burger.MenuItemName,
								MenuItemId = burger.MenuRefId,
								CondimentGroups = burger.CondimentsGroups,
								Prices = burger.Prices.ToList()
							},
							Sides = sides.Select(sides => sides.ComboMealItems.Where(side => largeSidesList.Any(y => side.MenuItemName.Contains(y)))).SelectMany(sideItem => sideItem.Select(x =>
							new Sides
							{
								GroupName = sides.FirstOrDefault().Name,
								Name = x.MenuItemName,
								MenuItemId = x.MenuRefId,
								Prices = x.Prices.ToList()
							})).ToList(),
							Drinks = largeDrinks.Select(x =>
							new Drinks
							{
								GroupName = drinks.FirstOrDefault().Name,
								Name = x.MenuItemName,
								MenuItemId = x.MenuRefId,
								Prices = x.Prices.ToList()
							}).ToList()

						};

						var smallMeal = new Meal
						{
							Name = "Small Meal",
							ALaCarte = new ALaCarte
							{
								Name = burger.MenuItemName,
								MenuItemId = burger.MenuRefId,
								CondimentGroups = burger.CondimentsGroups,
								Prices = burger.Prices.ToList()
							},
							Sides = sides.Select(sides => sides.ComboMealItems.Where(side => smallSidesList.Any(y => side.MenuItemName.Contains(y)))).SelectMany(sideItem => sideItem.Select(x =>
							new Sides
							{
								Name = x.MenuItemName,
								MenuItemId = x.MenuRefId,
								Prices = x.Prices.ToList()
							})).ToList(),
							Drinks = smallDrinks.Select(x =>
							new Drinks
							{
								Name = x.MenuItemName,
								MenuItemId = x.MenuRefId,
								Prices = x.Prices.ToList()
							}).ToList()

						};

						item.ALaCarte = aLaCarte;
						item.SmallMeal = smallMeal;
						item.MediumMeal = mediumMeal;
						item.LargeMeal = largeMeal;

						if (familyMealsList.Contains(item?.Name?.ToLower()))
						{
							item.FamilyCombos.AddRange(item.ComboGroups);
							item.FamilyCombos.ForEach(x => x.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty);
						}

						if (kidsJuniorMealsList.Contains(item?.Name))
						{
							item.KidsJuniorMeals.AddRange(item.ComboGroups);
							item.KidsJuniorMeals.ForEach(x => x.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty);
							item.KidsJuniorMeals.ForEach(x => x.ImageUrl = mealName?.images?.FirstOrDefault().url);
						}

						if (kingBoxMealsList.Contains(item?.Name))
						{
							item.KingBoxMeals.AddRange(item.ComboGroups);
							item.KingBoxMeals.ForEach(x => x.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty);
						}
					}
				}
			}
			var kingBox = tsMenu.ComboMeals.Where(x => kingBoxMealsList.Contains(x.Name)).ToList();

			return Result.Success(tsMenu);
		}
	}
}
