using System.Text.RegularExpressions;
using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.Extensions.Logging;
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

		private readonly ILogger<TSMenuBase> _logger;
		protected readonly TransactionService _transactionService;
		public string MenuName = $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()}";

		public TSMenuBase(ILogger<TSMenuBase> logger, TransactionService transactionService)
		{
			_logger = logger;
			_transactionService = transactionService;
		}

		private List<string> _mediumSidesList = new List<string>
		{
			"Medium Fries",
			"6pc Onion Rings",
			"Medium Nacho Cheese Loaded Fries",
			"Peri-Peri Loaded Fries",
			"Medium Bacon Loaded Fries"
		};

		private List<string> _largeSidesList = new List<string>
		{
			"Large Fries",
			"9pc Onion Rings",
			"Large Nacho Cheese Loaded Fries",
			"Large Bacon Loaded Fries"
		};

		private List<string> _kingJrDefaultItems = new List<string>
		{
			"Hamburger",
			"Cheeseburger",
			"4 Nuggets",
			"6 Nuggets",
			"King Jr Chicken Nuggets 4 Piece",
			"Double Cheeseburger",
			"Chicken Burger",
			"WHOPPER® Jr"
		};

		private List<string> _kingSizeComboDefaultItems = new List<string>
		{
			"WHOPPER® Jr",
			"WHOPPER®",
			"BIG KING®",
			"9 Nuggets",
			"Small Fries",
			"Pepsi Max 2 Litre"
		};

		private List<string> _kingBoxDefaultItems = new List<string>
		{
			"Peri-Peri Crispy Chicken",
			"Peri-Peri Crispy Chicken with Cheese",
			"Peri-Peri Original Chicken",
			"Peri-Peri Original Chicken with Cheese",
			"2 Chicken Wings",
			"Original Chilli Cheese Chicken",
		};

		private List<string> _favouritesDefaultItems = new List<string>
		{
			"Naruto Burger",
			"Naruto Bacon Burger",
			"Sasuke Burger",
			"Sasuke Bacon Burger"
		};

		private List<string> _unconventionalMeals = new List<string>
		{
			"Family Meals",
			"King Jr.® Meals",
			"Coupons",
			"Favourites",
            "King Value Meals"
        };

		public Task<Result<TSMenu>> GetTransactionServicesMenu(string LocRef, string RvcRef)
		{
			var tsMenu = new TSMenu();

			var menu = GetMenuFromTS(LocRef, RvcRef);

			var pricingSequenceCheck = GetPricingSequenceForStore(RvcRef);

			PopulateMenuSections(menu, tsMenu, pricingSequenceCheck);

			MapMenuItemsToMenuSections(menu, tsMenu, pricingSequenceCheck);

			PopulateTSMenu(menu, tsMenu);

			return Task.FromResult(Result.Success(tsMenu));
		}

		private async Task<Result<MenuResponse>> GetMenuFromTS(string locRef, string rvcRef)
		{
			_logger.LogInformation("Getting menu summaries. . .");
			var menuSummaries = await _transactionService.GetMenuSummaries(locRef, rvcRef);

			if (menuSummaries.IsFailure)
			{
				_logger.LogError($"Error retrieving menu summaries: {menuSummaries.Error}");
				return Result.Failure<MenuResponse>(menuSummaries.Error);
			}
			_logger.LogInformation("Menu summaries execution complete. . .");

			_logger.LogInformation("Getting TS menu from api . . .");

			var menu = await _transactionService.GetMenu(menuSummaries.Value.items[0].menuId, menuSummaries.Value.items[0].orgShortName,
				menuSummaries.Value.items[0].locRef, menuSummaries.Value.items[0].rvcRef);

			if (menu.Value == null)
			{
				_logger.LogError($"Error retrieving menu from TS api: {menu.Error}");
				return Result.Failure<MenuResponse>(menu.Error);
			}

			_logger.LogInformation("Successfully retrieved TS menu from api. . .");

			return Result.Success(menu.Value);
		}

		private Func<Price, bool> GetPricingSequenceForStore(string RvcRef)
		{
			return RvcRef == TSConstants.KioskRevenueCentre ?
						   p => p is not null && p.priceSequence == 1 || p?.priceSequence == 2 :
						   p => p is not null && p.priceSequence == 3 || p?.priceSequence == 4;
		}

		private void PopulateMenuSections(Task<Result<MenuResponse>>? menu, TSMenu tsMenu, Func<Price, bool> pricingSequenceCheck)
		{
			_logger.LogInformation("Populating TS menu sections. . .");

			menu?.Result.Value?.menuItems
								.SelectMany(x =>
								{
									var definition = x.definitions.FirstOrDefault();
									if (definition?.tags == null) return Enumerable.Empty<(string tag, List<string> tags, string name, string menuItemId, List<Price> prices)>();

									return definition.tags
										.Where(tag => tag.StartsWith(TSConstants.LevelOneTag) && !tag.Contains(TSConstants.Default))
										.Select(tag => (
											tag,
											tags: definition.tags.ToList(),
											name: definition.consumerName?.FirstOrDefault().Value ?? definition?.name?.FirstOrDefault().Value,
											menuItemId: x.menuItemId,
											prices: definition.prices ?? new List<Price>()
										));
								})
								.Where(item => item.prices.Any() && item.prices.Any(pricingSequenceCheck))
								.GroupBy(x => x.tag)
								.OrderBy(g => g.Key?.Split(TSConstants.TagSplit)[1])
								.ToList()
								.ForEach(section =>
									{
										tsMenu.Sections.Add(new Section
										{
											Title = section.Key ?? string.Empty,
											SectionItems = section.Select(item => new SectionItems
											{
												MenuItemId = item.menuItemId,
												ItemName = item.name,
												Tags = item.tags.OrderBy(x => x).ToList()
											}).ToList()
										});
									});

			_logger.LogInformation("Populating of menu sections complete. . .");
		}

		private void MapMenuItemsToMenuSections(Task<Result<MenuResponse>> menu, TSMenu tsMenu, Func<Price, bool> pricingSequenceCheck)
		{
			_logger.LogInformation("Mapping menu items to sections. . .");

			foreach (var section in tsMenu.Sections)
			{
				switch (section.StrippedTitle.DehumanizeTo<MenuSections>())
				{
					case MenuSections.Beverages:
						PopulateBeverages(tsMenu, menu.Result.Value, section, pricingSequenceCheck);
						break;
					case MenuSections.Desserts:
						PopulateDessert(tsMenu, menu.Result.Value, section, pricingSequenceCheck);
						break;
					default:
						PopulateCombos(tsMenu, menu.Result.Value, section, pricingSequenceCheck);
						break;
				}
				;

			}
			PopulateOutlierProducts(tsMenu, menu.Result.Value, pricingSequenceCheck);

			_logger.LogInformation("Mapping menu items to sections complete. . .");
		}

		private void PopulateTSMenu(Task<Result<MenuResponse>> menu, TSMenu tsMenu)
		{
			_logger.LogInformation("Populating TS menu. . .");

			Parallel.ForEach(tsMenu.ComboMeals, item =>
			{
				if (string.IsNullOrEmpty(item.Name) || !item.ComboGroups.Any())
				{
					_logger.LogError("Item name or combo groups are null or empty");
					return;
				}

				// Declare reusable values
				var sides = item.ComboGroups.Where(x => x.Name == TSConstants.Sides).ToList();
				var drinks = item.ComboGroups.Where(x => x.Name == TSConstants.Drinks).ToList();
				var mediumDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y =>
					!y.MenuItemName.Contains(TSConstants.Large) && !y.MenuItemName.Contains("500ml") && y.Tags is not null));
				var largeDrinks = drinks.SelectMany(x => x.ComboMealItems.Where(y =>
					!y.MenuItemName.Contains(TSConstants.Medium) && y.Tags is not null));
				var mainItem = item.ComboGroups.FirstOrDefault()?.ComboMealItems.FirstOrDefault();
				var mealName = menu.Result.Value.menuItems
					.SelectMany(x => x.definitions.Where(def => (def.consumerName?.FirstOrDefault().Value ?? def?.name?.FirstOrDefault().Value) == item.Name))
					.FirstOrDefault() ?? new Definition();
				var title = Regex.Replace(item.SectionTitle, @"[\d-]+", "").Trim();

				if (_unconventionalMeals.Any(title.Contains) && !item.Name.Contains(TSConstants.VeganRoyale) && !item.Tags.Any(tag => tag.Contains("Breakfast")))
				{
					HandleUnconventionalMeals(item, mealName, title);
				}
				else if (mainItem is not null)
				{
					item.ALaCarte = CreateAlaCarteItem(TSConstants.Only, mainItem, mealName);
					item.MediumMeal = CreateComboMeals(TSConstants.MediumMeal, item, mainItem, mealName, sides, drinks, mediumDrinks, _mediumSidesList);
					item.LargeMeal = CreateComboMeals(TSConstants.LargeMeal, item, mainItem, mealName, sides, drinks, largeDrinks, _largeSidesList);
				}
			});

			_logger.LogInformation("Populating of menu complete. . .");
		}

		private void HandleUnconventionalMeals(ComboMeals item, Definition mealName, string title)
		{
			var description = mealName?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
			var url = mealName?.images?.FirstOrDefault()?.url ?? string.Empty;

			if (title == MenuSections.FamilyMeals.Humanize() && !item.Name.Contains(TSConstants.KingBox))
			{
				item.FamilyCombos.AddRange(item.ComboGroups);
				foreach (var combo in item.FamilyCombos)
				{
					combo.Description = description;
					combo.ImageUrl = url;

					Parallel.ForEach(combo.ComboMealItems, comboMealItem =>
					{
						var cheeseBurgerItems = item.FamilyCombos.SelectMany(familyCombo =>
							familyCombo.ComboMealItems.Where(c => c.MenuItemName == TSConstants.CheeseBurger)).ToList();
						bool isCheeseBurgerDefaultSet = cheeseBurgerItems.Any(c => c.IsDefault);

						comboMealItem.IsDefault = _kingSizeComboDefaultItems.Any(defaultItem =>
								defaultItem.Contains(comboMealItem.MenuItemName)) ||
								(comboMealItem.MenuItemName == TSConstants.CheeseBurger && !isCheeseBurgerDefaultSet) ||
								(comboMealItem.MenuItemName == TSConstants.MediumFries && combo.Name == TSConstants.Sides)
								|| IsLowestDefaultItem(combo.ComboMealItems, comboMealItem);
					});
				}
			}

			if (title == MenuSections.KidsJuniorMeals.Humanize())
			{
				item.KidsJuniorMeals.AddRange(item.ComboGroups);
				Parallel.ForEach(item.KidsJuniorMeals, meal =>
				{
					meal.Description = description;
					meal.ImageUrl = url;

					Parallel.ForEach(meal.ComboMealItems, comboMealItem =>
					{
						comboMealItem.IsDefault = _kingJrDefaultItems.Any(defaultItem =>
								defaultItem.Contains(comboMealItem.MenuItemName)) ||
								IsLowestDefaultItem(meal.ComboMealItems, comboMealItem);
					});
				});
			}

			if (title == MenuSections.ChickenBurgers.Humanize() ||
				(title == MenuSections.FamilyMeals.Humanize() && item.Name.Contains(TSConstants.KingBox)) ||
				(title == MenuSections.Favourites.Humanize() && !item.ComboGroups.Any(group => group.IsTwoForDeal) && !item.Name.Contains(TSConstants.VeganRoyale) && !item.IsBundleMeal))
			{
				item.KingBoxMeals.AddRange(item.ComboGroups);
				Parallel.ForEach(item.KingBoxMeals, kingBoxMeal =>
				{
					kingBoxMeal.Description = description;
					kingBoxMeal.ImageUrl = url;

					Parallel.ForEach(kingBoxMeal.ComboMealItems, comboMealItem =>
					{
						comboMealItem.IsDefault = _favouritesDefaultItems.Any(defaultItem =>
								defaultItem.Contains(comboMealItem.MenuItemName)) ||
								IsLowestDefaultItem(kingBoxMeal.ComboMealItems, comboMealItem);
					});
				});
			}

			if (title == MenuSections.Coupons.Humanize() ||
				(title == KioskMenuSections.Favourites.Humanize() && (item.ComboGroups.Any(group => group.IsTwoForDeal) || item.IsBundleMeal)))
			{
				item.CouponMeals.AddRange(item.ComboGroups);
				Parallel.ForEach(item.CouponMeals, couponMeal =>
				{
					couponMeal.ImageUrl = url;

					Parallel.ForEach(couponMeal.ComboMealItems, comboMealItem =>
					{
						comboMealItem.IsDefault = IsLowestDefaultItem(couponMeal.ComboMealItems, comboMealItem);
					});
				});
			}

			if (title == KioskMenuSections.KingValueMeals.Humanize())
			{
				item.KingValueMeals.AddRange(item.ComboGroups);
				Parallel.ForEach(item.KingValueMeals, kingValueMeal =>
				{
					if (!kingValueMeal.Name.Contains(TSConstants.Fries) && !kingValueMeal.Name.Contains(TSConstants.Drinks))
					{
						item.ALaCarte = CreateAlaCarteItem(kingValueMeal.Name, item.KingValueMeals?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault(), mealName);
					}

					kingValueMeal.Description = description;
					kingValueMeal.ImageUrl = url;

					Parallel.ForEach(kingValueMeal.ComboMealItems, comboMealItem =>
					{
						comboMealItem.IsDefault = comboMealItem.MenuItemName.Contains(TSConstants.KingValue) || IsLowestDefaultItem(kingValueMeal.ComboMealItems, comboMealItem);
					});
				});
			}
		}

		private Meal CreateAlaCarteItem(string name, ComboMealItems mainItem, Definition mealName)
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
					Prices = mainItem.AlaCarteItemPrices?.ToList() ?? new List<Prices>(),
					Tags = mainItem.Tags
				}
			};
		}

		private Meal CreateComboMeals(string name, ComboMeals item, ComboMealItems mainItem, Definition mealName,
				IEnumerable<ComboGroups> sides, IEnumerable<ComboGroups> drinks, IEnumerable<ComboMealItems> drinkItems, List<string> sideList)
		{
			return new Meal
			{
				Name = name,
				Id = item.ComboGroups.FirstOrDefault()?.ComboMealId ?? string.Empty,
				ALaCarte = new ALaCarte
				{
					Name = mainItem.MenuItemName,
					MenuItemId = mainItem.MenuRefId,
					CondimentGroups = mainItem.CondimentsGroups,
					Prices = mainItem.ComboPrices.ToList(),
					ImageUrl = mealName?.images?.FirstOrDefault()?.url ?? string.Empty,
				},
				Sides = sides.SelectMany(side => side.ComboMealItems.Where(sideItem => sideList.Contains(sideItem.MenuItemName)))
							 .Select(sideItem => new Sides
							 {
								 GroupName = sides.First().Name,
								 Name = sideItem.MenuItemName,
								 MenuItemId = sideItem.MenuRefId,
								 Prices = sideItem.ComboPrices.ToList(),
								 ImageUrl = sideItem.ImageUrl,
								 CondimentGroups = sideItem.CondimentsGroups,
								 IsDefault = sideItem.Tags?.Any(tag => tag.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? false
							 }).ToList(),
				Drinks = drinkItems.Select(drink => new Drinks
				{
					GroupName = drinks.First().Name,
					Name = drink.MenuItemName,
					MenuItemId = drink.MenuRefId,
					Prices = drink.ComboPrices.ToList(),
					ImageUrl = drink.ImageUrl,
					IsDefault = drink.Tags?.Any(tag => tag.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? false,
					DrinkType = drink.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? MenuSections.HotBeverages.Humanize(),
					DrinkTags = drink.Tags ?? new List<string>()
				}).ToList()
			};
		}

		private bool IsLowestDefaultItem(IEnumerable<ComboMealItems> comboMealItems, ComboMealItems comboMealItem)
		{
			var lowestTag = comboMealItems
					.SelectMany(item => item.Tags ?? Enumerable.Empty<string>())
					.Where(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase))
					.OrderBy(tag => int.TryParse(tag.Substring(TSConstants.Default.Length).Trim(), out var num) ? num : int.MaxValue)
					.FirstOrDefault();

			return !string.IsNullOrEmpty(lowestTag) && comboMealItem.Tags is not null && comboMealItem.Tags.Any(tag => tag.Contains(lowestTag));
		}

		private void PopulateBeverages(TSMenu tsMenu, MenuResponse menu, Section section, Func<Price, bool> pricingSequenceCheck)
		{
			tsMenu.Beverages.AddRange(
								menu.menuItems
									.Where(x => x.definitions?.FirstOrDefault() is { } def
												&& def.tags?.Any(tag => tag == section.Title) == true
												&& def.prices?.Any() == true
												&& def.prices.Any(pricingSequenceCheck))
									.SelectMany(x =>
									{
										var def = x.definitions.First();
										return new List<Drinks>
										{
											new Drinks
											{
												MenuItemId = x.menuItemId,
												Name = def.consumerName?.FirstOrDefault().Value ?? def?.name?.FirstOrDefault().Value
												?? string.Empty,
												Description = def.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
												ImageUrl = def.images?.FirstOrDefault()?.url ?? string.Empty,
												DrinkType = section.Title,
												DrinkTags = def.tags ?? new List<string>(),
												Prices = def.prices?
													.Where(pricingSequenceCheck)
													.Select(price => new Prices
													{
														Price = price.price,
														PricingTier = price.priceSequence
													})
													.ToList() ?? new List<Prices>()
											}
										};
									})
								.ToList());
		}

		private void PopulateOutlierProducts(TSMenu tsMenu, MenuResponse menu, Func<Price, bool> pricingSequenceCheck)
		{
			tsMenu.OutlierProducts.AddRange(menu.menuItems
												.Where(x =>
												(
													(
														x.definitions?.FirstOrDefault()?.tags?.FirstOrDefault()?.Contains(MenuSections.SidesAndDips.Humanize()) == true
														&& x.definitions.Any(d => d.tags.Any(y =>
															y.Contains(TSConstants.Default)
															|| y.Contains(TSConstants.LoadedFries)
															|| y.Contains("Dips & Sauces")
														))
													))
												&& x.definitions?.FirstOrDefault()?.prices?.Any(pricingSequenceCheck) == true
											).SelectMany(x => new List<Meal>
											{
												new Meal
												{
													Name = x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value 
														?? x?.definitions?.FirstOrDefault()?.name?.FirstOrDefault().Value ?? string.Empty,
													ALaCarte =  new ALaCarte 
													{
														MenuItemId = x.menuItemId,
														Name = x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value 
															?? x.definitions?.FirstOrDefault()?.name?.FirstOrDefault().Value ?? string.Empty,
														Description = x.definitions?.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
														ImageUrl = x.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
														CondimentGroups = new CondimentsGroups
														{
															Condiments = x?.definitions?.FirstOrDefault()?.condimentGroupRules?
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
																						var ci = menu.condimentItems.FirstOrDefault(ci => ci.condimentId == cir
																						&& ci.definitions.FirstOrDefault()?.prices is not null) ?? new CondimentItem();

																						return ci.definitions
																									.Take(1)
																									.SelectMany(d => d.prices
																													.Where(pricingSequenceCheck)
																													.Select(_ => new CondimentRefItems
																													{
																														Name = ci.definitions.FirstOrDefault()?.consumerName.FirstOrDefault().Value 
																															?? ci?.definitions?.FirstOrDefault()?.name?.FirstOrDefault().Value ?? string.Empty,
																														CondimentId = ci.condimentId.ToString(),
																														Prices = d.prices.Where(pricingSequenceCheck).Select(price => new Prices
																														{
																															Price = price.price,
																															PricingTier = price.priceSequence
																														}),
																														ImageUrl = ci.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty
																													}));

																					}))
															}).ToList() ?? new List<Condiments>()
														},
														Prices = x.definitions?.FirstOrDefault()?.prices?.Where(pricingSequenceCheck)
															.Select(price => new Prices
															{
																Price = price.price,
																PricingTier = price.priceSequence
															})
															.ToList() ?? new List<Prices>(),
														Tags = x.definitions?.FirstOrDefault()?.tags ?? new List<string>()
														}
												}
											})
											.ToList());

			tsMenu.OutlierProducts.AddRange(
											menu.menuItems
												.Where(x =>
													x.definitions?.FirstOrDefault() is { } def
													&& def.tags != null
													&& def.tags.Any(tag => tag == "01-03-Favourites")
													&& def.prices?.Any(pricingSequenceCheck) == true
													&& ((def.consumerName?.FirstOrDefault().Value
															?? def.name?.FirstOrDefault().Value
															?? string.Empty)
														.Contains("T-Shirt", StringComparison.OrdinalIgnoreCase))
												)
												.Select(x =>
												{
													var def = x.definitions.First();

													return new Meal
													{
														Name = def.consumerName?.FirstOrDefault().Value
																?? def.name?.FirstOrDefault().Value ?? string.Empty,
														ALaCarte = new ALaCarte
														{
															MenuItemId = x.menuItemId,
															Name = def.consumerName?.FirstOrDefault().Value
																	?? def.name?.FirstOrDefault().Value ?? string.Empty,
															Description = def.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
															ImageUrl = def.images?.FirstOrDefault()?.url ?? string.Empty,


															CondimentGroups = new CondimentsGroups
															{
																Condiments = def.condimentGroupRules?
																	.OrderByDescending(cgr => cgr.condimentGroupRef)
																	.Select(cgr => new Condiments
																	{
																		Name = menu.condimentGroups
																			.Where(cg => cg.condimentGroupId == cgr.condimentGroupRef
																							&& cg.consumerDescription is not null)
																			.Select(cg => cg.consumerDescription.FirstOrDefault().Value)
																			.FirstOrDefault() ?? string.Empty,
																		CondimentGroupRefId = cgr.condimentGroupRef,
																		MaximumCount = cgr.maximumCount,
																		MinimumCount = cgr.minimumCount,
																		CondimentRefItems = menu.condimentGroups
																			.Where(cg => cg.condimentGroupId == cgr.condimentGroupRef)
																			.SelectMany(cg => cg.condimentItemRefs.SelectMany(cir =>
																			{
																				var ci = menu.condimentItems.FirstOrDefault(ci =>
																								ci.condimentId == cir
																								&& ci.definitions.FirstOrDefault()?.prices is not null)
																							?? new CondimentItem();

																				return ci.definitions
																					.Take(1)
																					.SelectMany(d => d.prices
																						.Where(pricingSequenceCheck)
																						.Select(price => new CondimentRefItems
																						{
																							Name = ci.definitions.FirstOrDefault()?.consumerName.FirstOrDefault().Value
																									?? ci.definitions.FirstOrDefault()?.name?.FirstOrDefault().Value ?? string.Empty,
																							CondimentId = ci.condimentId.ToString(),
																							Prices = d.prices.Where(pricingSequenceCheck)
																								.Select(p => new Prices
																								{
																									Price = p.price,
																									PricingTier = p.priceSequence
																								}),
																							ImageUrl = ci.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
																							Tags = d.tags ?? new List<string>()
																						}));
																			}))
																	}).ToList() ?? new List<Condiments>()
															},

															Prices = def.prices
																.Where(pricingSequenceCheck)
																.Select(price => new Prices
																{
																	Price = price.price,
																	PricingTier = price.priceSequence
																})
																.ToList(),

															Tags = def.tags ?? new List<string>()
														}
													};
												})
												.ToList()
);
		}

		private void PopulateDessert(TSMenu tsMenu, MenuResponse menu, Section section, Func<Price, bool> pricingSequenceCheck)
		{
			tsMenu.Desserts.AddRange(menu.menuItems
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.Any(tag => tag == section.Title) == true)
											.SelectMany(x => new List<Dessert>
											{
												new Dessert
												{
													MenuItemId = x.menuItemId,
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value 
														?? x?.definitions?.FirstOrDefault()?.name?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
													CondimentsGroups = new CondimentsGroups
													{
														Condiments = x?.definitions?.FirstOrDefault()?.condimentGroupRules?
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
																					var ci = menu.condimentItems.FirstOrDefault(ci => ci.condimentId == cir
																					&& ci.definitions.FirstOrDefault()?.prices is not null) ?? new CondimentItem();

																					return ci.definitions
																								.Take(1)
																								.SelectMany(d => d.prices
																												.Where(pricingSequenceCheck)
																												.Select(_ => new CondimentRefItems
																												{
																													Name = ci.definitions.FirstOrDefault()?.consumerName.FirstOrDefault().Value 
																													?? ci?.definitions?.FirstOrDefault()?.name?.FirstOrDefault().Value ?? string.Empty,
																													CondimentId = ci.condimentId.ToString(),
																													Prices = d.prices.Where(pricingSequenceCheck).Select(price => new Prices
																													{
																														Price = price.price,
																														PricingTier = price.priceSequence
																													}),
																													ImageUrl = ci.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty
																												}));

																				}))
														}).ToList() ?? new List<Condiments>()
													},
													Prices = x.definitions.FirstOrDefault()?.prices?.Where(pricingSequenceCheck)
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
									Name = menu.menuItems.Where(x => x.menuItemId == meal.MenuItemRef.ToString())
									.Select(x => x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value 
										?? x?.definitions?.FirstOrDefault()?.name?.FirstOrDefault().Value).FirstOrDefault() ?? string.Empty,
									Tags = menu.menuItems.FirstOrDefault(x => x.menuItemId == meal.MenuItemRef.ToString())?.definitions?.FirstOrDefault()?.tags ?? new List<string>(),
									SectionTitle = section.Title,
									ComboGroups = meal.ComboGroups.Where(x => x.menuItems.Any(x => (x.prices is not null || x.prices.Any()) && x.prices.Any(pricingSequenceCheck))).Select(comboGroup => new ComboGroups
									{
										Name = comboGroup.name,
										ComboMealId = meal.comboMealId.ToString(),
										Count = comboGroup.count,
										IsMainGroup = comboGroup.isMainGroup,
										ComboMealItems = comboGroup.menuItems.Where(item => item.prices is not null && item.prices.Any() && item.prices.Any(pricingSequenceCheck)).Select(menuItem => new ComboMealItems
										{
											MenuRefId = menuItem.menuItemRef.ToString(),
											MenuItemName = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value 
												?? menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions?.FirstOrDefault()?.name?.FirstOrDefault().Value ?? string.Empty,
											Description = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
											Count = menuItem.count,
											ImageUrl = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url
											?? string.Empty,
											Tags = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions.FirstOrDefault()?.tags ?? new List<string>(),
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
												}) ?? new List<Prices>(),

											CondimentsGroups = new CondimentsGroups
											{
												Condiments = menu.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.definitions?.FirstOrDefault()?.condimentGroupRules?
												.Where(x => x.condimentGroupRef != 253 && x.condimentGroupRef != 256 && x.condimentGroupRef != 206 && x.condimentGroupRef != 255 && x.condimentGroupRef != 254).OrderByDescending(x => x.condimentGroupRef).Select(x =>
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
																			var ci = menu.condimentItems.FirstOrDefault(ci => ci.condimentId == cir
																			&& ci.definitions.FirstOrDefault()?.prices is not null) ?? new CondimentItem();

																			return ci.definitions
																						.Take(1)
																						.SelectMany(d => d.prices
																										.Where(pricingSequenceCheck)
																										.Select(_ => new CondimentRefItems
																										{
																											Name = ci.definitions.FirstOrDefault()?.consumerName.FirstOrDefault().Value
																												?? ci?.definitions?.FirstOrDefault()?.name?.FirstOrDefault().Value ?? string.Empty,
																											CondimentId = ci.condimentId.ToString(),
																											Prices = d.prices.Where(pricingSequenceCheck).Select(price => new Prices
																											{
																												Price = price.price,
																												PricingTier = price.priceSequence
																											}),
																											ImageUrl = ci.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
																											Tags = d?.tags ?? new List<string>()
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
