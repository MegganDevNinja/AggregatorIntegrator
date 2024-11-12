using System.Text.RegularExpressions;
using Common;
using CSharpFunctionalExtensions;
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

		public TSMenuBase(ILogger<TSMenuBase> logger, TransactionService transactionService, IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_logger = logger;
			_transactionService = transactionService;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		protected async Task<Result<TSMenu>> GetTransactionServicesMenu(string LocRef, string RvcRef)
		{
			var menuSummaries = await _transactionService.GetMenuSummaries(LocRef, RvcRef);

			if(menuSummaries.IsFailure)
			{
				_logger.LogError($"Error retrieving menu summaries: {menuSummaries.Error}");
				return Result.Failure<TSMenu>(menuSummaries.Error);
			}

			var menu = await _transactionService.GetMenu(menuSummaries.Value.items[0].menuId, menuSummaries.Value.items[0].orgShortName,
				menuSummaries.Value.items[0].locRef, menuSummaries.Value.items[0].rvcRef);

			//var jsonData = JsonConvert.SerializeObject(menu);
			//System.IO.File.WriteAllText(@"C:\Users\Stefan\Desktop\MenuGeneration\TS-Output.txt", jsonData);

			var tsMenu = new TSMenu();

			Func<Price, bool> pricingSequenceCheck = RvcRef == "701" ?
			   p => p is not null && p.priceSequence == 1 || p.priceSequence == 2 :
			   p => p is not null && p.priceSequence == 3 || p.priceSequence == 4;
			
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


			var mediumSidesList = new List<string>
			{
				"Med Fries",
				"Onion Rings 6 Piece",
				"Nacho Cheese Loaded Fries",
				"Peri-Peri Loaded Fries",
				"Bacon Loaded Fries"
			};

			var largeSidesList = new List<string>
			{
				"Lrg Fries",
				"Onion Rings 9 Piece",
			};

			var familyMealsList = new List<string>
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
				"Chicken Nuggets 4 Pc",
				"Chicken Nuggets 6 Pc",
				"King Jr Chicken Nuggets 4 Piece",
				"Double Cheeseburger",
				"Chicken Burger",
				"Whopper Jr."
			};

			var kingBoxMealsList = new List<string>
			{
				"Peri-Peri Crispy Chicken King Box",
				"Peri-Peri Crispy Chicken Cheese King Box",
				"KingBox Peri Crispy Chicken Cheese",
				"KingBox Peri Crispy Chicken"
			};

			var kingSizeComboDefaultItems = new List<string>
			{
				"Whopper Jr.",
				"Whopper",
				"Big King",
				"Chicken Nuggets 9 Piece",
				"Sml Fries",
				"Pepsi Max 2L"
			};

			var kingBoxDefaultItems = new List<string>
			{
				"Peri Crispy Chicken",
				"Peri Crispy Chicken Cheese",
				"Peri Original Chicken",
				"Peri Original Chicken Cheese",
				"Chicken Wings 2 Pc",
				"Original Chicken Chilli Cheese"
			};

			var unconventionalMeals = new List<string>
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

			foreach (var item in tsMenu.ComboMeals)
			{
				if (string.IsNullOrEmpty(item.Name))
					continue;
				
				if (item.ComboGroups.Any())
				{

					var sides = item.ComboGroups.Where(x => x.Name == "Sides");
					var drinks = item.ComboGroups.Where(x => x.Name == "Drinks");
					var mediumDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y => !y.MenuItemName.Contains("Lrg") && !y.MenuItemName.Contains(TSConstants.Large) && y.Tags is not null && y.Tags.Count > 1));
					var largeDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y => !y.MenuItemName.Contains("Med") && y.Tags is not null && y.Tags.Count > 1));
					var mainItem = item.ComboGroups.FirstOrDefault().ComboMealItems.FirstOrDefault();
					var mealName = menu.Value.menuItems.SelectMany(x => x.definitions.Where(x => x.consumerName?.FirstOrDefault().Value == item.Name)).FirstOrDefault();

					var title = Regex.Replace(item.SectionTitle, @"[\d-]+", "").Trim();
			
					if (unconventionalMeals.Any(title.Contains) || unconventionalMeals.Any(meal => item.Name == meal))
					{
						if (title == GetDescription(MenuSections.FamilyMeals) && !item.Name.Contains("King Box"))
						{
							item.FamilyCombos.AddRange(item.ComboGroups);
							item.FamilyCombos.ForEach(combo =>
							{
								combo.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
								combo.ImageUrl = mealName.images?.FirstOrDefault()?.url;
								combo.ComboMealItems.ToList().ForEach(comboMealItem =>
								{
									var cheeseBurgerItems = item.FamilyCombos.SelectMany(combo => 
										combo.ComboMealItems.Where(item => item.MenuItemName == TSConstants.CheeseBurger)).ToList();
									bool isCheeseBurgerDefaultSet = cheeseBurgerItems.Any(item => item.IsDefault);

									comboMealItem.IsDefault = kingSizeComboDefaultItems.Any(item => item.Contains(comboMealItem.MenuItemName))
									|| comboMealItem.MenuItemName == TSConstants.CheeseBurger && !isCheeseBurgerDefaultSet ? true : false
									|| comboMealItem.MenuItemName == TSConstants.MedFries && combo.Name == TSConstants.Sides ? true : false;
								});
							});
						}

						if (title == GetDescription(MenuSections.KidsJuniorMeals))
						{
							item.KidsJuniorMeals.AddRange(item.ComboGroups);
							item.KidsJuniorMeals.ForEach(meal =>
							{
								meal.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
								meal.ImageUrl = mealName?.images?.FirstOrDefault()?.url;
								meal.ComboMealItems.ToList().ForEach(comboMealItem =>
								{
									comboMealItem.IsDefault = kingJrDefaultItems.Any(item => item.Contains(comboMealItem.MenuItemName))
									|| IsLowestDefaultItem(meal.ComboMealItems, comboMealItem);
								});
							});
						}

						if (title == GetDescription(MenuSections.ChickenBurgers) || (title == GetDescription(MenuSections.FamilyMeals) && item.Name.Contains("King Box"))
							|| title == GetDescription(MenuSections.Favourites) && !item.Name.Contains("2"))
						{
							item.KingBoxMeals.AddRange(item.ComboGroups);
							item.KingBoxMeals.ForEach(kingBoxMeal =>
							{
								kingBoxMeal.Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
								kingBoxMeal.ImageUrl = mealName?.images?.FirstOrDefault()?.url;
								kingBoxMeal.ComboMealItems.ToList().ForEach(comboMealItem =>
								{
									comboMealItem.IsDefault = kingBoxDefaultItems.Any(item => item.Contains(comboMealItem.MenuItemName))
									|| IsLowestDefaultItem(kingBoxMeal.ComboMealItems, comboMealItem);
								});
							});
						}

						if (title == GetDescription(MenuSections.Coupons) || title == GetDescription(KioskMenuSections.Favourites) && item.Name.Contains("2"))
						{
							item.CouponMeals.AddRange(item.ComboGroups);
							item.CouponMeals.ForEach(couponMeal =>
							{
								couponMeal.ImageUrl = mealName?.images?.FirstOrDefault()?.url;
								couponMeal.ComboMealItems.ToList().ForEach(comboMealItem =>
								{
									comboMealItem.IsDefault = IsLowestDefaultItem(couponMeal.ComboMealItems, comboMealItem);
								});
							});
						}

						if(title == GetDescription(KioskMenuSections.Savers))
						{
							item.SaversMeals.AddRange(item.ComboGroups);
							item.SaversMeals.ForEach(saversMeal =>
							{
								saversMeal.ImageUrl = mealName?.images?.FirstOrDefault()?.url;
								saversMeal.ComboMealItems.ToList().ForEach(comboMealItem =>
								{
									comboMealItem.IsDefault = IsLowestDefaultItem(saversMeal.ComboMealItems, comboMealItem);
								});
							});
						}
					}
					else
					{
						if (mainItem is not null)
						{
							var aLaCarte = new Meal
							{
								Name = "Only",
								ALaCarte = new ALaCarte
								{
									Name = mainItem.MenuItemName,
									MenuItemId = mainItem.MenuRefId,
									Description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
									ImageUrl = mainItem.ImageUrl,
									CondimentGroups = mainItem.CondimentsGroups,
									Prices = mainItem.AlaCarteItemPrices is not null ? mainItem.AlaCarteItemPrices.ToList() : new List<Prices>()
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
									Prices = mainItem.ComboPrices.ToList(),
									ImageUrl = mealName?.images?.Select(x => x.url).FirstOrDefault(),
								},
								Sides = sides.Select(sides => sides.ComboMealItems.Where(side => mediumSidesList.Any(y => side.MenuItemName == y))).SelectMany(sideItem => sideItem.Select(x =>
								new Sides
								{
									GroupName = sides.FirstOrDefault().Name,
									Name = x.MenuItemName,
									MenuItemId = x.MenuRefId,
									Prices = x.ComboPrices.ToList(),
									ImageUrl = x.ImageUrl,
									IsDefault = x.Tags is not null && x.Tags.Any(x => x.Contains("Default", StringComparison.OrdinalIgnoreCase))
								})).ToList(),
								Drinks = mediumDrinks.Select(x =>
								new Drinks
								{
									GroupName = drinks.FirstOrDefault().Name,
									Name = x.MenuItemName,
									ImageUrl = x.ImageUrl,
									MenuItemId = x.MenuRefId,
									Prices = x.ComboPrices.ToList(),
									IsDefault = x.Tags is null ? false : x.Tags.Any(x => x.Contains("Default", StringComparison.OrdinalIgnoreCase)),
									DrinkType = x.Tags is null ? "Hot Beverages" : x.Tags.Where(x => !x.Contains("Default", StringComparison.OrdinalIgnoreCase)).FirstOrDefault().ToString(),
									DrinkTags = x.Tags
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
									Prices = mainItem.ComboPrices.ToList(),
									ImageUrl = mealName?.images?.Select(x => x.url).FirstOrDefault(),
								},
								Sides = sides.Select(sides => sides.ComboMealItems.Where(side => largeSidesList.Any(y => side.MenuItemName == y))).SelectMany(sideItem => sideItem.Select(x =>
								new Sides
								{
									GroupName = sides.FirstOrDefault().Name,
									Name = x.MenuItemName,
									MenuItemId = x.MenuRefId,
									Prices = x.ComboPrices.ToList(),
									ImageUrl = x.ImageUrl,
									IsDefault = x.Tags is not null && x.Tags.Any(x => x.Contains("Default", StringComparison.OrdinalIgnoreCase))
								})).ToList(),
								Drinks = largeDrinks.Select(x =>
								new Drinks
								{
									GroupName = drinks.FirstOrDefault().Name,
									Name = x.MenuItemName,
									MenuItemId = x.MenuRefId,
									Prices = x.ComboPrices.ToList(),
									IsDefault = x.Tags is null ? false : x.Tags.Any(x => x.Contains("Default", StringComparison.OrdinalIgnoreCase)),
									ImageUrl = x.ImageUrl,
									DrinkType = x.Tags is null ? "Hot Beverages" : x.Tags.Where(x => !x.Contains("Default", StringComparison.OrdinalIgnoreCase)).FirstOrDefault().ToString(),
									DrinkTags = x.Tags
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

		public bool IsLowestDefaultItem(IEnumerable<ComboMealItems> comboMealItems, ComboMealItems comboMealItem)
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
