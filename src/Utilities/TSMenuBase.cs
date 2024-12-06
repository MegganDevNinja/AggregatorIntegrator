using System.Text.RegularExpressions;
using AngleSharp.Html;
using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using PoS;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using static Utilities.Enums;
using MenuResponse = PoS.TransactionServices.Menus.MenuResponse;
using Section = PoS.TransactionServices.DTO.Section;

namespace Utilities
{
	public abstract class TSMenuBase
	{
		private static SemaphoreSlim menuSempahore = new SemaphoreSlim(1, 1);

		private readonly ILogger<TSMenuBase> _logger;
		protected readonly TransactionService _transactionService;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		public string MenuName = $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()}";
		private static List<string> mediumSidesList = new List<string>
			{
				"Med Fries",
				"Onion Rings 6 Piece",
				"Nacho Cheese Loaded Fries",
				"Peri-Peri Loaded Fries",
				"Bacon Loaded Fries"
			};

		private static List<string> largeSidesList = new List<string>
			{
				"Lrg Fries",
				"Onion Rings 9 Piece",
			};

		private static List<string> familyMealsList = new List<string>
			{
				"Hamburger Value Meal",
				"Cheeseburger Value Meal",
				"Whopper Jr Value Meal",
				"Chicken Burger Value Meal",
				"Double Chilli Cheeseburger Value Meal",
				"Double Cheeseburger Value Meal",
				"Double Whopper Jr Value Meal",
				"Crunch Burger Value Meal"
			};

		private static List<string> kidsJuniorMealsList = new List<string>
			{
				"King Jr Burger Meal",
				"King Jr Cheeseburger Meal",
				"King Jr 4pc Chicken Nugget Meal",
				"King Jr 6pc Chicken Nugget Meal",
				"King Jr Double Cheeseburger Meal",
				"King Jr Chicken Burger Meal",
				"King Jr Whopper Meal"
			};

		private static List<string> kingJrDefaultItems = new List<string>
			{
				"Hamburger",
				"Cheeseburger",
				"Chicken Nuggets 4 Pc",
				"Chicken Nuggets 6 Pc",
				"King Jr Chicken Nuggets 4 Piece",
				"Double Cheeseburger",
				"Chicken Burger",
				"Whopper Jr."
			};

		private static List<string> kingBoxMealsList = new List<string>
			{
				"Peri-Peri Crispy Chicken King Box",
				"Peri-Peri Crispy Chicken Cheese King Box",
				"KingBox Peri Crispy Chicken Cheese",
				"KingBox Peri Crispy Chicken"
			};

		private static List<string> kingSizeComboDefaultItems = new List<string>
			{
				"Whopper Jr.",
				"Whopper",
				"Big King",
				"Chicken Nuggets 9 Piece",
				"Sml Fries",
				"Pepsi Max 2L"
			};

		private static List<string> kingBoxDefaultItems = new List<string>
			{
				"Peri Crispy Chicken",
				"Peri Crispy Chicken Cheese",
				"Peri Original Chicken",
				"Peri Original Chicken Cheese",
				"Chicken Wings 2 Pc",
				"Original Chicken Chilli Cheese"
			};

		private static List<string> unconventionalMeals = new List<string>
			{
				"Family Meals",
				"King Jr.® Meals",
				"Coupons",
				"Favourites",
				"Savers",
				"Peri-Peri Crispy Chicken King Box",
				"Peri-Peri Crispy Chicken Cheese King Box",
				"Peri-Peri Original Chicken King Box",
				"Peri-Peri Original Chicken Cheese King Box",
				"Whopper King Box",
				"Big King King Box",
				"Big King Chicken King Box",
				"Original Chicken Chilli Cheese King Box",
				"Extra Long Chilli Cheeseburger King Box",
			};
		public TSMenuBase(ILogger<TSMenuBase> logger, TransactionService transactionService, IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_logger = logger;
			_transactionService = transactionService;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		protected async Task<Result<TSMenu>> GetTransactionServicesMenu(string LocRef, string RvcRef)
		{
			_logger.LogInformation("Getting menu summaries. . .");
			var menuSummaries = await _transactionService.GetMenuSummaries(LocRef, RvcRef);

			if(menuSummaries.IsFailure)
			{
				_logger.LogError($"Error retrieving menu summaries: {menuSummaries.Error}");
				return Result.Failure<TSMenu>(menuSummaries.Error);
			}
			_logger.LogInformation("Menu summaries execution complete. . .");

			_logger.LogInformation("Getting TS menu from api . . .");
			
			var menu = await _transactionService.GetMenu(menuSummaries.Value.items[0].menuId, menuSummaries.Value.items[0].orgShortName,
				menuSummaries.Value.items[0].locRef, menuSummaries.Value.items[0].rvcRef);

			_logger.LogInformation("Successfully retrieved TS menu from api. . .");


			//var jsonData = JsonConvert.SerializeObject(menu);
			//System.IO.File.WriteAllText(@"C:\Users\Stefan\Desktop\MenuGeneration\TS-Output.txt", jsonData);

			var tsMenu = new TSMenu();

			Func<Price, bool> pricingSequenceCheck = RvcRef == "701" ?
			   p => p is not null && p.priceSequence == 1 || p.priceSequence == 2 :
			   p => p is not null && p.priceSequence == 3 || p.priceSequence == 4;

			_logger.LogInformation("Populating TS menu sections. . .");

			menu.Value.menuItems
						.Select(x => new
						{
							tag = x.definitions.FirstOrDefault()?.tags?.OrderBy(x => x).FirstOrDefault(),
							tags = x.definitions.FirstOrDefault()?.tags,
							name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value,
							menuItemId = x.menuItemId,
							prices = x.definitions?.FirstOrDefault()?.prices
						})
						.Where(tag => tag.tag != null && tag.prices.Any() && tag.prices.Any(pricingSequenceCheck) && !tag.tag.Contains("Promotions") && !tag.tag.Contains("Default"))
						.GroupBy(x => x.tag)
						.OrderBy(g => g?.Key?.Split("-")[1])
						.ToList()
						.ForEach(section =>
						{
							tsMenu.Sections.Add(new Section
							{
								Title = section.Key,
								SectionItems = section.Select(item => new SectionItems
								{
									MenuItemId = item.menuItemId,
									ItemName = item.name,
									Tags = item?.tags.OrderBy(x => x).ToList()
								}).ToList()
							});
						});

			_logger.LogInformation("Populating of menu sections complete. . .");

			_logger.LogInformation("Mapping menu items to sections. . .");

			foreach (var section in tsMenu.Sections)
			{
				switch (section.StrippedTitle)
				{
					case "Beverages":
						PopulateBeverages(tsMenu, menu.Value, section, pricingSequenceCheck);
						break;
					case "Desserts":
						PopulateDessert(tsMenu, menu.Value, section, pricingSequenceCheck);
						break;
					default:
						PopulateCombos(tsMenu, menu.Value, section, pricingSequenceCheck);
						break;
				};

			}
			PopulateOutlierProducts(tsMenu, menu.Value, pricingSequenceCheck);

			_logger.LogInformation("Mapping menu items to sections complete. . .");

			_logger.LogInformation("Populating TS menu. . .");

			Parallel.ForEach(tsMenu.ComboMeals, item =>
			{
				if (string.IsNullOrEmpty(item.Name) || !item.ComboGroups.Any())
					return;

				// Pre-compute reusable values
				var sides = item.ComboGroups.Where(x => x.Name == "Sides").ToList();
				var drinks = item.ComboGroups.Where(x => x.Name == "Drinks").ToList();
				var mediumDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y =>
					!y.MenuItemName.Contains("Lrg") && !y.MenuItemName.Contains(TSConstants.Large) && y.Tags?.Count > 1));
				var largeDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y =>
					!y.MenuItemName.Contains("Med") && y.Tags?.Count > 1));
				var mainItem = item.ComboGroups.FirstOrDefault()?.ComboMealItems.FirstOrDefault();
				var mealName = menu.Value.menuItems
					.SelectMany(x => x.definitions.Where(def => def.consumerName?.FirstOrDefault().Value == item.Name))
					.FirstOrDefault();
				var title = Regex.Replace(item.SectionTitle, @"[\d-]+", "").Trim();

				// Unconventional meals processing
				if (unconventionalMeals.Any(title.Contains) || unconventionalMeals.Any(meal => item.Name == meal))
				{
					// Additional unconventional meals cases
					HandleUnconventionalMeals(item, mealName, title, mediumDrinks, largeDrinks);
				}
				else if (mainItem != null) // Standard meals processing
				{
					item.ALaCarte = CreateMeal("Only", mainItem, mealName);

					item.MediumMeal = CreateMealWithDetails("Medium Meal", item, mainItem, mealName, sides, drinks, mediumDrinks, mediumSidesList);
					item.LargeMeal = CreateMealWithDetails("Large Meal", item, mainItem, mealName, sides, drinks, largeDrinks, largeSidesList);
				}
			});

			_logger.LogInformation("Populating of menu complete. . .");

			return Result.Success(tsMenu);
		}

		static void HandleUnconventionalMeals(ComboMeals item, Definition mealName, string title,
		IEnumerable<ComboMealItems> mediumDrinks, IEnumerable<ComboMealItems> largeDrinks)
		{
			if (title == MenuSections.FamilyMeals.Humanize() && !item.Name.Contains("King Box"))
			{
				item.FamilyCombos.AddRange(item.ComboGroups);
				Parallel.ForEach(item.FamilyCombos, combo =>
				{
					combo.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
					combo.ImageUrl = mealName?.images?.FirstOrDefault()?.url;

					Parallel.ForEach(combo.ComboMealItems, comboMealItem =>
					{
						var cheeseBurgerItems = item.FamilyCombos.SelectMany(familyCombo =>
							familyCombo.ComboMealItems.Where(c => c.MenuItemName == TSConstants.CheeseBurger)).ToList();
						bool isCheeseBurgerDefaultSet = cheeseBurgerItems.Any(c => c.IsDefault);

						comboMealItem.IsDefault = kingSizeComboDefaultItems.Any(defaultItem =>
								defaultItem.Contains(comboMealItem.MenuItemName)) ||
								(comboMealItem.MenuItemName == TSConstants.CheeseBurger && !isCheeseBurgerDefaultSet) ||
								(comboMealItem.MenuItemName == TSConstants.MedFries && combo.Name == TSConstants.Sides);
					});
				});
			}

			if (title == MenuSections.KidsJuniorMeals.Humanize())
			{
				item.KidsJuniorMeals.AddRange(item.ComboGroups);
				Parallel.ForEach(item.KidsJuniorMeals, meal =>
				{
					meal.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
					meal.ImageUrl = mealName?.images?.FirstOrDefault()?.url;

					Parallel.ForEach(meal.ComboMealItems, comboMealItem =>
					{
						comboMealItem.IsDefault = kingJrDefaultItems.Any(defaultItem =>
								defaultItem.Contains(comboMealItem.MenuItemName)) ||
								IsLowestDefaultItem(meal.ComboMealItems, comboMealItem);
					});
				});
			}

			if (title == MenuSections.ChickenBurgers.Humanize() ||
				(title == MenuSections.FamilyMeals.Humanize() && item.Name.Contains("King Box")) ||
				(title == MenuSections.Favourites.Humanize() && !item.Name.Contains("2")))
			{
				item.KingBoxMeals.AddRange(item.ComboGroups);
				Parallel.ForEach(item.KingBoxMeals, kingBoxMeal =>
				{
					kingBoxMeal.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
					kingBoxMeal.ImageUrl = mealName?.images?.FirstOrDefault()?.url;

					Parallel.ForEach(kingBoxMeal.ComboMealItems, comboMealItem =>
					{
						comboMealItem.IsDefault = kingBoxDefaultItems.Any(defaultItem =>
								defaultItem.Contains(comboMealItem.MenuItemName)) ||
								IsLowestDefaultItem(kingBoxMeal.ComboMealItems, comboMealItem);
					});
				});
			}

			if (title == MenuSections.Coupons.Humanize() ||
				(title == KioskMenuSections.Favourites.Humanize() && item.Name.Contains("2")))
			{
				item.CouponMeals.AddRange(item.ComboGroups);
				Parallel.ForEach(item.CouponMeals, couponMeal =>
				{
					couponMeal.ImageUrl = mealName?.images?.FirstOrDefault()?.url;

					Parallel.ForEach(couponMeal.ComboMealItems, comboMealItem =>
					{
						comboMealItem.IsDefault = IsLowestDefaultItem(couponMeal.ComboMealItems, comboMealItem);
					});
				});
			}

			if (title == KioskMenuSections.Savers.Humanize())
			{
				item.SaversMeals.AddRange(item.ComboGroups);
				Parallel.ForEach(item.SaversMeals, saversMeal =>
				{
					saversMeal.ImageUrl = mealName?.images?.FirstOrDefault()?.url;

					Parallel.ForEach(saversMeal.ComboMealItems, comboMealItem =>
					{
						comboMealItem.IsDefault = IsLowestDefaultItem(saversMeal.ComboMealItems, comboMealItem);
					});
				});
			}
		}


		static Meal CreateMealWithDetails(string name, ComboMeals item, ComboMealItems mainItem, Definition mealName,
				IEnumerable<ComboGroups> sides, IEnumerable<ComboGroups> drinks, IEnumerable<ComboMealItems> drinkItems, List<string> sideList)
		{
			return new Meal
			{
				Name = name,
				Id = item.ComboGroups.Select(x => x.ComboMealId).FirstOrDefault(),
				ALaCarte = new ALaCarte
				{
					Name = mainItem.MenuItemName,
					MenuItemId = mainItem.MenuRefId,
					CondimentGroups = mainItem.CondimentsGroups,
					Prices = mainItem.ComboPrices.ToList(),
					ImageUrl = mealName?.images?.FirstOrDefault()?.url,
				},
				Sides = sides.SelectMany(side => side.ComboMealItems.Where(sideItem => sideList.Contains(sideItem.MenuItemName)))
							 .Select(sideItem => new Sides
							 {
								 GroupName = sides.First().Name,
								 Name = sideItem.MenuItemName,
								 MenuItemId = sideItem.MenuRefId,
								 Prices = sideItem.ComboPrices.ToList(),
								 ImageUrl = sideItem.ImageUrl,
								 IsDefault = sideItem.Tags?.Any(tag => tag.Contains("Default", StringComparison.OrdinalIgnoreCase)) ?? false
							 }).ToList(),
				Drinks = drinkItems.Select(drink => new Drinks
				{
					GroupName = drinks.First().Name,
					Name = drink.MenuItemName,
					MenuItemId = drink.MenuRefId,
					Prices = drink.ComboPrices.ToList(),
					ImageUrl = drink.ImageUrl,
					IsDefault = drink.Tags?.Any(tag => tag.Contains("Default", StringComparison.OrdinalIgnoreCase)) ?? false,
					DrinkType = drink.Tags?.FirstOrDefault(tag => !tag.Contains("Default", StringComparison.OrdinalIgnoreCase)) ?? "Hot Beverages",
					DrinkTags = drink.Tags
				}).ToList()
			};
		}

		// Helper functions
		static Meal CreateMeal(string name, ComboMealItems mainItem, Definition mealName)
		{
			return new Meal
			{
				Name = name,
				ALaCarte = new ALaCarte
				{
					Name = mainItem.MenuItemName,
					MenuItemId = mainItem.MenuRefId,
					Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
					ImageUrl = mainItem.ImageUrl,
					CondimentGroups = mainItem.CondimentsGroups,
					Prices = mainItem.AlaCarteItemPrices?.ToList() ?? new List<Prices>()
				}
			};
		}

		public static bool IsLowestDefaultItem(IEnumerable<ComboMealItems> comboMealItems, ComboMealItems comboMealItem)
		{
			var lowestTag = comboMealItems.Select(item => item)
				.Where(item => item.Tags is not null && item.Tags.Any(tag => tag.StartsWith("Default")))
				.Select(item => item.Tags.FirstOrDefault(tag => tag.StartsWith("Default"))).FirstOrDefault();

			return !string.IsNullOrEmpty(lowestTag) && comboMealItem.Tags is not null && comboMealItem.Tags.Any(tag => tag.Contains(lowestTag));
		}

		private void PopulateBeverages(TSMenu tsMenu, MenuResponse menu, Section section, Func<Price, bool> pricingSequenceCheck)
		{
			tsMenu.Beverages.AddRange(menu.menuItems 
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.OrderBy(x => x).FirstOrDefault() == section.Title && x.definitions.FirstOrDefault()?.prices is not null
											&& x.definitions.FirstOrDefault().prices.Any())
											.SelectMany(x => new List<Drinks>
											{
												new Drinks
												{
													MenuItemId = x.menuItemId,
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
													DrinkType = section.Title,
													DrinkTags = x.definitions.FirstOrDefault()?.tags,
													Prices = x.definitions.FirstOrDefault()?.prices?.Where(pricingSequenceCheck)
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

		private void PopulateOutlierProducts(TSMenu tsMenu, MenuResponse menu, Func<Price, bool> pricingSequenceCheck)
		{
			tsMenu.OutlierProducts.AddRange(menu.menuItems
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.FirstOrDefault() == "01-19-Sides & Dips" && x.definitions.Any(x => x.tags.Any(y => y.Contains("Default"))))
											.SelectMany(x => new List<Meal>
											{
												new Meal
												{
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value,
													ALaCarte =  new ALaCarte {
													MenuItemId = x.menuItemId,
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
													CondimentGroups = new CondimentsGroups
													{
														Condiments = new List<Condiments>(),
													},
													Prices = x.definitions.FirstOrDefault()?.prices?.Where(pricingSequenceCheck)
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
		}

		private void PopulateDessert(TSMenu tsMenu, MenuResponse menu, Section section, Func<Price, bool> pricingSequenceCheck)
		{
			tsMenu.Desserts.AddRange(menu.menuItems
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.FirstOrDefault() == section.Title)
											.SelectMany(x => new List<Dessert>
											{
												new Dessert
												{
													MenuItemId = x.menuItemId,
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
													Prices = x.definitions.FirstOrDefault()?.prices?.Where(pricingSequenceCheck)
														.Select(price => new Prices
														{
															Price = price.price,
															PricingTier = price.priceSequence
														})
														.ToList() ?? new List<Prices>(),
													Tags = x.definitions.FirstOrDefault()?.tags
												}
											})
											.ToList());
		}

		private void PopulateCombos(TSMenu tsMenu, MenuResponse menu, Section section, Func<Price, bool> pricingSequenceCheck)
		{
			menu.comboMeals
							.Select(x => new { Name = x.name, MenuItemRef = x.menuItemRef, x.comboMealId, ComboGroups = x.comboGroups })
							.Where(x => section.SectionItems.Any(si => si.MenuItemId == x.MenuItemRef.ToString()))
							.ToList()
							.ForEach(meal =>
							{
								tsMenu.ComboMeals.Add(new ComboMeals
								{
									Name = menu.menuItems.Where(x => x.menuItemId == meal.MenuItemRef.ToString()).Select(x => x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value).FirstOrDefault(),
									SectionTitle = section.Title,
									ComboGroups = meal.ComboGroups.Where(x => x.menuItems.Any(x => x.prices is not null && x.prices.Any(pricingSequenceCheck))).Select(comboGroup => new ComboGroups
									{
										Name = comboGroup.name,
										ComboMealId = meal.comboMealId.ToString(),
										Count = comboGroup.count,
										IsMainGroup = comboGroup.isMainGroup,
										ComboMealItems = comboGroup.menuItems.Where(item => item.prices is not null && item.prices.Any()).Select(menuItem => new ComboMealItems
										{
											MenuRefId = menuItem.menuItemRef.ToString(),
											MenuItemName = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.name?.FirstOrDefault().Value ?? "",
											Count = menuItem.count,
											ImageUrl = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions?.FirstOrDefault().images?.FirstOrDefault().url ?? "",
											Tags = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions.FirstOrDefault().tags,
											ComboPrices = menuItem.prices.Where(pricingSequenceCheck).Select(price =>
												new Prices
												{
													Price = price.price,
													PricingTier = price.priceSequence
												}),
											AlaCarteItemPrices = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions[0].prices?.Where(pricingSequenceCheck).Select(price =>
												new Prices
												{
													Price = price.price,
													PricingTier = price.priceSequence
												}),

											CondimentsGroups = new CondimentsGroups
											{
												//MaximumCount = 
												Condiments = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString()).definitions?.FirstOrDefault()?.condimentGroupRules?
												.Where(x => x.condimentGroupRef != 253 && x.condimentGroupRef != 256 && x.condimentGroupRef != 206).OrderByDescending(x => x.condimentGroupRef).Select(x =>
												new Condiments
												{
													Name = menu.condimentGroups
																		.Where(cg => cg.condimentGroupId == x.condimentGroupRef && cg.consumerDescription is not null).Select(x => x.consumerDescription.FirstOrDefault().Value).FirstOrDefault() ?? string.Empty,


													CondimentGroupRefId = x?.condimentGroupRef,
													MaximumCount = x.maximumCount,
													MinimumCount = x.minimumCount,
													CondimentRefItems = menu.condimentGroups
																		.Where(cg => cg.condimentGroupId == x.condimentGroupRef)
																		.SelectMany(cg => cg.condimentItemRefs
																		.SelectMany(cir =>
																		{
																			var ci = menu.condimentItems.FirstOrDefault(ci => ci.condimentId == cir && ci.definitions.FirstOrDefault()?.prices is not null);

																			return ci.definitions
																						.Take(1)
																						.SelectMany(d => d.prices
																										.Where(pricingSequenceCheck)
																										.Select(_ => new CondimentRefItems
																										{
																											Name = ci.name.FirstOrDefault().Value,
																											CondimentId = ci.condimentId.ToString(),
																											Prices = d.prices.Where(pricingSequenceCheck).Select(price => new Prices
																											{
																												Price = price.price,
																												PricingTier = price.priceSequence
																											}),
																											ImageUrl = ci.definitions?.FirstOrDefault().images?.FirstOrDefault().url
																										}));

																		}))
												}).ToList() ?? new List<Condiments>()
											},
										}).ToList()
									})
								});
							});
		}
	}
}
