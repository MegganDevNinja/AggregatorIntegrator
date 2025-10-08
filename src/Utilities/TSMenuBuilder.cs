using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using Utilities.Services;
using static Utilities.Enums;

namespace Utilities
{
	public class TSMenuBuilder : ITSMenuBuilder
	{
		private readonly ILogger<TSMenuBuilder> _logger;
		private readonly TransactionService _transactionService;
		private TSMenu _tsMenu = new();
		private MenuResponse _menuResponse = new();
		private string _rvcRef;
		private MenuGenerationSettings _menuGenerationSettings;
		private static readonly Regex _cleanTitle = new(@"[\d-]+", RegexOptions.Compiled);
		private static readonly StringComparer _ignoreCase = StringComparer.OrdinalIgnoreCase;
		private Dictionary<string, Definition> _mealDefinition = new();
		private ConcurrentDictionary<string, Result<MenuResponse>> _cachedMenuResponse = new();


		public TSMenuBuilder(TransactionService transactionService, ILogger<TSMenuBuilder> logger, IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_logger = logger;
			_transactionService = transactionService;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

        public async Task<Result<MenuResponse>> GetMenuFromTS(string locRef, string rvcRef)
        {
			_tsMenu = new TSMenu();
			_menuResponse = new MenuResponse();
            _rvcRef = rvcRef;

            var menuSummaries = await GetMenuSummaries(locRef);

            if (menuSummaries.IsFailure)
            {
                _logger.LogError($"Error occurred retrieving menu summaries... {menuSummaries.Error}");
                return Result.Failure<MenuResponse>($"Error occurred retrieving menu summaries... {menuSummaries.Error}");
            }

            var menu = await GetMenu(menuSummaries.Value);

			var menuResponse = menu.Value ?? new MenuResponse();
			_cachedMenuResponse.TryAdd(locRef, menuResponse);

			return Result.Success(menuResponse);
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

		public ITSMenuBuilder PopulateMenuSections(string rvcRef, bool noShakes)
		{
			//_tsMenu = new TSMenu();
			_logger.LogInformation("Populating TS menu sections. . .");

			var comboMeals = RemoveDesserts(rvcRef);
			comboMeals = RemoveShakes(noShakes);

			var menuSections = (comboMeals ?? new List<TSComboMeals>())
						.GroupBy(x => x.Tags.FirstOrDefault(tag => tag.StartsWith("01")))
						.OrderBy(tag => tag?.Key?.Split(TSConstants.TagSplit)[1]);

			foreach (var section in menuSections?.Where(sectionKey => sectionKey.Key is not null) ?? Enumerable.Empty<IGrouping<string, TSComboMeals>>())
			{
				
				if (!noShakes && section?.Key?.Contains(MenuSections.Desserts.Humanize()) == true)
				{
					if (rvcRef != TSConstants.KioskRevenueCentre)
					{
						_tsMenu?.Sections.Add(new Section
						{
							OrderIndex = 21,
							Title = MenuSections.Shakes.Humanize(),
							ComboMeals = section?.ToList() ?? new List<TSComboMeals>()
						});
					}
					else
					{
						_tsMenu?.Sections.Add(new Section
						{
							OrderIndex = int.Parse(section?.Key?.Split("-")[1] ?? "0"),
							Title = section?.Key ?? string.Empty,
							ComboMeals = section?.Where(name => noShakes ? !name.Name.Contains("Shake") : !string.IsNullOrEmpty(name.Name)).ToList() ?? new List<TSComboMeals>()
						});
					}
				}
				else
				{
					_tsMenu?.Sections.Add(new Section
					{
						OrderIndex = int.Parse(section?.Key?.Split("-")[1] ?? "0"),
						Title = section?.Key ?? string.Empty,
						ComboMeals = section?.Where(name => noShakes ? !name.Name.Contains("Shake") : !string.IsNullOrEmpty(name.Name)).ToList() ?? new List<TSComboMeals>()
					});
				}
			}

			_logger.LogInformation("Populating of menu sections complete. . .");

			return this;
		}

		private List<TSComboMeals> RemoveDesserts(string rvcRef)
		{
			return rvcRef != TSConstants.KioskRevenueCentre
								? _tsMenu.TSComboMeals.Where(meal => !IsDessertItem(meal?.Tags)).ToList()
								: _tsMenu.TSComboMeals ?? new List<TSComboMeals>();
		}

		private List<TSComboMeals> RemoveShakes(bool noShakes)
		{
			if(!noShakes)
				return _tsMenu.TSComboMeals ?? new List<TSComboMeals>();

			var filteredMeals = _tsMenu.TSComboMeals?
				.Where(meal => !IsShakeItem(meal?.Tags ?? new()))
				.Select(meal =>
				{
					meal.ComboGroups = meal.ComboGroups
						.Select(group =>
						{
							group.ComboMealItems = group.ComboMealItems
								?.Where(item => !item.Tags.Any(tag =>
									tag.Contains("Shakes", StringComparison.OrdinalIgnoreCase)))
								.ToList() ?? new();
							return group;
						})
						.ToList();
					return meal;
				})
				.ToList() ?? new List<TSComboMeals>();

			return filteredMeals;
		}

		public ITSMenuBuilder ConfigureBeverages()
		{
			AddBeverageTypeSection(MenuSections.ColdBeverages.Humanize(), "02-01");
			AddBeverageTypeSection(MenuSections.Shakes.Humanize(), "02-02");
			AddBeverageTypeSection(MenuSections.EspressoBeverages.Humanize(), "02-03");
			//.GroupBy(exclusion => TSConstants.BeverageExclusions.Replace(exclusion.Name, "").Trim()).ToList());

			_tsMenu.Sections.RemoveAll(section => section.StrippedTitle == MenuSections.Beverages.Humanize());
			return this;
		}

		public void AddBeverageTypeSection(string sectionTitle, string tag)
		{
			var beverages = _tsMenu.Sections.Where(section => section.StrippedTitle == MenuSections.Beverages.Humanize())
				.SelectMany(beverage => beverage.ComboMeals?.Where(bev => bev.Tags.Any(t => t.StartsWith(tag)) == true) ?? new List<TSComboMeals>());

			_tsMenu.Sections.Add(new Section
			{
				Title = sectionTitle,
				ComboMeals = beverages.ToList()
			});
		}

		public ITSMenuBuilder MapMenuItemsToMenuSections()
		{
			_logger.LogInformation("Mapping menu items to sections. . .");

			foreach (var section in _tsMenu.Sections)
			{
				switch (section.StrippedTitle.DehumanizeTo<MenuSections>())
				{
					case MenuSections.Beverages:
						PopulateBeverages();
						break;
					case MenuSections.Desserts:
						//PopulateDessert();
						PopulateShakes();
						break;
					default:
						//PopulateComboMeals(section, false, false);
						break;
				};

			}
			//PopulateOutlierProducts(false);

			_logger.LogInformation("Mapping menu items to sections complete. . .");

			return this;
		}

		public ITSMenuBuilder PopulateBeverages()
		{
			_tsMenu.Beverages.AddRange(_menuResponse.menuItems.Where(IsBeverageWithoutShakeTagAndHasValidPrice)
											.SelectMany(x => new List<Drinks>
											{
												new Drinks
												{
													MenuItemId = x.menuItemId,
													Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
													ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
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


		private bool IsBeverageWithoutShakeTagAndHasValidPrice(MenuItem x)
		{
			var def = x?.definitions?.FirstOrDefault();
			var tags = def?.tags;
			return tags?.Any(tag => tag.Contains(MenuSections.Beverages.Humanize())) == true
						  && tags?.All(tag => !tag.Contains(MenuSections.Shakes.Humanize())) == true
						  && def?.prices?.Any(GetMenuPricingSequence(_rvcRef)) == true;
		}


		public ITSMenuBuilder ConfigureDesserts(string rvcRef)
		{
			if (rvcRef == TSConstants.KioskRevenueCentre)
			{
				_tsMenu.Desserts.AddRange(_menuResponse.menuItems
												.Where(x => x.definitions?.FirstOrDefault()?.tags?.Any(tag => tag.Contains(MenuSections.Desserts.Humanize())) ?? false)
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
			}
			return this;
		}

		public ITSMenuBuilder PopulateShakes()
		{
			//_tsMenu.Sections.RemoveAll(section => section.StrippedTitle == MenuSections.Shakes.Humanize());
			//_tsMenu.Sections.Select(section => section.ComboMeals.SelectMany(combo => combo.ComboGroups.Where(group => group.Name.Contains(TSConstants.Drinks)).Select(drinks =>
			//drinks.)
			//_tsMenu.Beverages.AddRange(_menuResponse.menuItems
			//								.Where(x => (x.definitions?.FirstOrDefault()?.prices.Any() ?? false) 
			//								&& (x.definitions?.FirstOrDefault()?.tags?.Any(tag => tag.Contains(MenuSections.Shakes.Humanize())) ?? false))
			//								.SelectMany(x => new List<Drinks>
			//								{
			//									new Drinks
			//									{
			//										MenuItemId = x.menuItemId,
			//										Name = x.definitions.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
			//										Description = x.definitions.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
			//										ImageUrl = x.definitions.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
			//										Prices = x.definitions.FirstOrDefault()?.prices?.Where(GetMenuPricingSequence(_rvcRef))
			//											.Select(price => new Prices
			//											{
			//												Price = price.price,
			//												PricingTier = price.priceSequence
			//											})
			//											.ToList() ?? new List<Prices>(),
			//										DrinkTags = x.definitions.FirstOrDefault()?.tags ?? new List<string>()
			//									}
			//								})
			//								.ToList());

			return this;
		}

		public ITSMenuBuilder PopulateComboMeals(string locRef, string rvcRef, bool isHalaal, bool noShakes)
		{
			_tsMenu = new TSMenu();
			_menuResponse = _cachedMenuResponse[locRef].Value;

			var validMeals = _menuResponse?.menuItems?
								.Where(menuItem =>
								{
									var def = menuItem?.definitions?.FirstOrDefault();
									return menuItem is not null
										&& menuItem.definitions?.Any() == true
										&& def?.prices?.Any() == true
										&& def.prices.Any(GetMenuPricingSequence(rvcRef));
								})
								.Join(_menuResponse?.comboMeals ?? new List<ComboMeal>(),
									menuItem => menuItem.menuItemId,
									comboMeal => comboMeal.comboMealId.ToString(),
									(menuItem, comboMeal) => new
									{
										comboMeal.comboMealId,
										comboMeal.comboGroups,
										Definition = menuItem.definitions.FirstOrDefault()
									})
								.GroupBy(meal =>
								{
									var name = meal.Definition?.consumerName?.FirstOrDefault().Value ?? string.Empty;
									return TSConstants.SideGroups.FirstOrDefault(sg => name.Contains(sg));
								});

			foreach (var group in validMeals.Where(meal => meal.Key is null))
			{
				var meals = group.Select(meal =>
				{
					var comboGroups = meal.comboGroups?
						.Select(group =>
						{
							var menuItems = GetItems(isHalaal, noShakes);
							var comboMealItems = group?.menuItems?
								.Join(menuItems ?? new List<MenuItem>(),
									comboItem => comboItem.menuItemRef.ToString(),
									menuItem => menuItem.menuItemId,
									(comboItem, menuItem) =>
									{
										var def = menuItem?.definitions?.FirstOrDefault(d => d?.prices?.Any() == true && d.prices.Any(GetMenuPricingSequence(rvcRef)));
										if (def == null) return null;

										var hasTags = def.tags?.Any() == true;
										var validCondimentGroupIds = new[] { 253, 254, 255, 256, 206 };
										var condimentGroups = _menuResponse?.condimentGroups?.
											Where(cg => !validCondimentGroupIds.Contains(cg.condimentGroupId));
										var defCondimentRules = def.condimentGroupRules?.
											Where(rule => !validCondimentGroupIds.Contains(rule.condimentGroupRef));

										return new ComboMealItems
										{
											MenuRefId = menuItem?.menuItemId ?? string.Empty,
											MenuItemName = def.consumerName?.FirstOrDefault().Value ?? string.Empty,
											IsDefault = hasTags ? IsLowestDefaultItem(def?.tags) : false,
											Description = def.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
											ImageUrl = def.images?.FirstOrDefault()?.url ?? string.Empty,
											Tags = def.tags ?? new List<string>(),
											CondimentsGroups = new CondimentsGroups
											{
												Condiments = defCondimentRules?
													.Select(rule => new Condiments
													{
														Name = condimentGroups?.FirstOrDefault(cg => cg.condimentGroupId == rule.condimentGroupRef)
															?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
														CondimentGroupRefId = rule.condimentGroupRef,
														MaximumCount = rule.maximumCount,
														MinimumCount = rule.minimumCount,
														CondimentRefItems = condimentGroups?
															.FirstOrDefault(cg => cg.condimentGroupId == rule.condimentGroupRef)?
															.condimentItemRefs.Where(itemId => _menuResponse?.condimentItems.Any(condiment => condiment.condimentId == itemId
															&& condiment?.definitions?.FirstOrDefault()?.prices.Any(GetMenuPricingSequence(rvcRef)) == true) ?? false)
															.Select(condimentId =>
															{
																var condiment = _menuResponse?.condimentItems?
																	.FirstOrDefault(ci => ci.condimentId == condimentId);
																var condimentDef = condiment?.definitions?.FirstOrDefault();

																return new CondimentRefItems
																{
																	Name = condimentDef?.consumerName?.FirstOrDefault().Value ?? string.Empty,
																	CondimentId = condiment?.condimentId.ToString() ?? string.Empty,
																	ImageUrl = condimentDef?.images?.FirstOrDefault()?.url ?? string.Empty,
																	Prices = condimentDef?.prices?
																		.Where(GetMenuPricingSequence(rvcRef))
																		.Select(p => new Prices
																		{
																			Price = p.price,
																			PricingTier = p.priceSequence
																		}).ToList() ?? new List<Prices>()
																};
															}).ToList() ?? new List<CondimentRefItems>()

													}).ToList() ?? new List<Condiments>()
											},
											ComboPrices = comboItem?.prices?
												.Where(GetMenuPricingSequence(rvcRef))
												.Select(p => new Prices
												{
													Price = p.price,
													PricingTier = p.priceSequence
												}).ToList() ?? new List<Prices>()
										};
									})
								.Where(item => item != null)
								.ToList() ?? new List<ComboMealItems>();

							return new ComboGroups
							{
								Name = group?.name ?? string.Empty,
								ComboMealId = meal.comboMealId.ToString(),
								IsMainGroup = group?.isMainGroup ?? false,
								ComboMealItems = comboMealItems
							};
						}).ToList() ?? new List<ComboGroups>();

					return new TSComboMeals
					{
						ComboMealId = meal.comboMealId,
						Name = meal.Definition?.consumerName?.FirstOrDefault().Value ?? string.Empty,
						Description = meal.Definition?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
						ImageUrl = meal.Definition?.images?.FirstOrDefault()?.url ?? string.Empty,
						ComboGroups = comboGroups,
						Tags = meal.Definition?.tags ?? new List<string>()
					};
				}).ToList();

				_tsMenu.TSComboMeals.AddRange(meals);
			}



			foreach (var group in validMeals.Where(meal => meal.Key is not null))
			{
				var groupedComboMeals = new List<TSComboMeals>();
				var groupDefinition = group?.FirstOrDefault()?.Definition;
				var comboGroups = group
								.SelectMany(item =>
								{
									var itemDefinition = item?.Definition;

									return item.comboGroups.Select(combo =>
									{
										var comboMealItems = combo?.menuItems?
											.Join(_menuResponse?.menuItems ?? new List<MenuItem>(),
												comboItem => comboItem.menuItemRef.ToString(),
												menuItem => menuItem.menuItemId,
												(comboItem, menuItem) =>
												{
													var def = menuItem?.definitions?.FirstOrDefault(d =>
														d?.prices?.Any() == true &&
														d.prices.Any(GetMenuPricingSequence(rvcRef)));

													if (def == null) return null;

													var hasTags = def.tags?.Any() == true;
													var validCondimentGroupIds = new[] { 253, 254, 255, 256, 206 };

													var condimentGroups = _menuResponse?.condimentGroups?
														.Where(cg => !validCondimentGroupIds.Contains(cg.condimentGroupId));

													var defCondimentRules = def.condimentGroupRules?
														.Where(rule => !validCondimentGroupIds.Contains(rule.condimentGroupRef));

													return new ComboMealItems
													{
														MenuRefId = menuItem.menuItemId,
														MenuItemName = def.consumerName?.FirstOrDefault().Value ?? string.Empty,
														Description = def.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
														ImageUrl = def.images?.FirstOrDefault()?.url ?? string.Empty,
														Tags = hasTags ? def.tags : new List<string>(),
														CondimentsGroups = new CondimentsGroups
														{
															Condiments = defCondimentRules?
																.Select(rule => new Condiments
																{
																	Name = condimentGroups?.FirstOrDefault(cg => cg.condimentGroupId == rule.condimentGroupRef)?
																		.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
																	CondimentGroupRefId = rule.condimentGroupRef,
																	MaximumCount = rule.maximumCount,
																	MinimumCount = rule.minimumCount,
																	CondimentRefItems = condimentGroups?
																		.FirstOrDefault(cg => cg.condimentGroupId == rule.condimentGroupRef)?
																		.condimentItemRefs
																		.Select(condimentId =>
																		{
																			var condiment = _menuResponse?.condimentItems
																				.FirstOrDefault(ci => ci.condimentId == condimentId);
																			var condimentDef = condiment?.definitions?.FirstOrDefault();

																			return new CondimentRefItems
																			{
																				Name = condimentDef?.consumerName?.FirstOrDefault().Value ?? string.Empty,
																				CondimentId = condiment?.condimentId.ToString() ?? string.Empty,
																				ImageUrl = condimentDef?.images?.FirstOrDefault()?.url ?? string.Empty,
																				Prices = condimentDef?.prices?
																					.Where(GetMenuPricingSequence(rvcRef))
																					.Select(p => new Prices
																					{
																						Price = p.price,
																						PricingTier = p.priceSequence
																					}).ToList() ?? new List<Prices>()
																			};
																		}).ToList() ?? new List<CondimentRefItems>()
																}).ToList() ?? new List<Condiments>()
														},
														ComboPrices = comboItem?.prices?
															.Where(GetMenuPricingSequence(rvcRef))
															.Select(p => new Prices
															{
																Price = p.price,
																PricingTier = p.priceSequence
															}).ToList() ?? new List<Prices>()
													};
												})
											.Where(x => x != null)
											.ToList() ?? new List<ComboMealItems>();

										return new ComboGroups
										{
											Name = combo?.name ?? itemDefinition?.consumerName?.FirstOrDefault().Value ?? string.Empty,
											ComboMealId = item?.comboMealId.ToString() ?? string.Empty,
											IsMainGroup = combo?.isMainGroup ?? false,
											ComboMealItems = comboMealItems
										};
									});
								}).ToList() ?? new List<ComboGroups>();

								groupedComboMeals.Add(new TSComboMeals
								{
									ComboMealId = 0,
									Name = group.Key ?? string.Empty,
									Description = groupDefinition?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
									ImageUrl = groupDefinition?.images?.FirstOrDefault()?.url ?? string.Empty,
									ComboGroups = comboGroups,
									Tags = groupDefinition?.tags ?? new List<string>()
								});

				_tsMenu.TSComboMeals.AddRange(groupedComboMeals);
			}

			return this;
		}

		public ITSMenuBuilder PopulateAlacarteItems(string rvcRef, bool isHalaal, bool noShakes)
		{
			var menuItems = GetItems(isHalaal, noShakes);

			var groupedItems = menuItems?
									.Where(menuItem =>
									{
										var definition = menuItem?.definitions?.FirstOrDefault();
										return menuItem?.definitions?.Any() == true
											&& definition?.prices?.Any() == true
											&& definition.prices.Any(GetMenuPricingSequence(rvcRef))
											&& definition.consumerName != null
											&& (
												menuItem.familyGroupRef is 1014 or 2001 or 2101 or 2111 or 1012 ||
												(menuItem.familyGroupRef == 1013 && definition.tags?.Any(tag => tag.Contains(TSConstants.Fries)) == true)
												|| (menuItem.familyGroupRef == 1015 && definition.tags?.Any(tag => tag.Contains(TSConstants.DipsAndSauces)) == true)
											);
									})
									.GroupBy(menuItem =>
									{
										var definition = menuItem?.definitions?.FirstOrDefault();
										var name = definition?.consumerName?.FirstOrDefault().Value ?? string.Empty;
										 
										return name.Contains("Dip") || name.Contains("Sachet") 
										? TSConstants.DipsAndSauces
										: TSConstants.SideGroups.FirstOrDefault(group => name.Contains(group)) 
											?? TSConstants.BeverageExclusions.Replace(name, "").Trim();
									}).ToList();


			//Add alacarte items
			_tsMenu.TSComboMeals.AddRange(groupedItems?
				.Select(menuItem =>
				{
					var definition = menuItem?.Key == TSConstants.DipsAndSauces
					? menuItem?.LastOrDefault()?.definitions?.FirstOrDefault()
					: menuItem?.FirstOrDefault()?.definitions?.FirstOrDefault();
					return new TSComboMeals
					{
						ComboMealId = 0,
						Name = menuItem?.Key ?? string.Empty,
						Description = definition?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
						ImageUrl = definition?.images?.FirstOrDefault()?.url ?? string.Empty,
						ComboPrices = definition?.prices.Where(GetMenuPricingSequence(rvcRef))
									.Select(price => new Prices
									{
										Price = price.price,
										PricingTier = price.priceSequence
									})
								.ToList() ?? new List<Prices>(),
						ComboGroups = menuItem?
										.SelectMany(item => item.definitions?
											.Select(def =>
											{
												var price = def?.prices.FirstOrDefault(GetMenuPricingSequence(rvcRef));
												var validCondimentGroupIds = new[] { 253, 254, 255, 256, 206, 241 };

												var condimentGroups = _menuResponse?.condimentGroups?
													.Where(cg => !validCondimentGroupIds.Contains(cg.condimentGroupId));

												var defCondimentRules = def?.condimentGroupRules?
													.Where(rule => !validCondimentGroupIds.Contains(rule.condimentGroupRef));

												return new ComboGroups
												{
													Name = def?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													MenuItemId = item?.menuItemId ?? string.Empty,
													Prices = new Prices
													{
														Price = price.price,
														PricingTier = price.priceSequence
													},
													CondimentGroups = new CondimentsGroups
													{
														Condiments = defCondimentRules?
																.Select(rule => new Condiments
																{
																	Name = condimentGroups?.FirstOrDefault(cg => cg.condimentGroupId == rule.condimentGroupRef)?
																		.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
																	CondimentGroupRefId = rule.condimentGroupRef,
																	MaximumCount = rule.maximumCount,
																	MinimumCount = rule.minimumCount,
																	CondimentRefItems = condimentGroups?
																		.FirstOrDefault(cg => cg.condimentGroupId == rule.condimentGroupRef)?
																		.condimentItemRefs
																		.Select(condimentId =>
																		{
																			var condiment = _menuResponse?.condimentItems
																				.FirstOrDefault(ci => ci.condimentId == condimentId);
																			var condimentDef = condiment?.definitions?.FirstOrDefault();

																			return new CondimentRefItems
																			{
																				Name = condimentDef?.consumerName?.FirstOrDefault().Value ?? string.Empty,
																				CondimentId = condiment?.condimentId.ToString() ?? string.Empty,
																				ImageUrl = condimentDef?.images?.FirstOrDefault()?.url ?? string.Empty,
																				Prices = condimentDef?.prices?
																					.Where(GetMenuPricingSequence(rvcRef))
																					.Select(p => new Prices
																					{
																						Price = p.price,
																						PricingTier = p.priceSequence
																					}).ToList() ?? new List<Prices>()
																			};
																		}).ToList() ?? new List<CondimentRefItems>()
																}).ToList() ?? new List<Condiments>()
													}
												};
										}) ?? new List<ComboGroups>()).ToList() 
									?? new List<ComboGroups>(),
						Tags = definition?.tags ?? new List<string>()
					};
				}) ?? new List<TSComboMeals>());

			return this;
		}

		public ITSMenuBuilder PopulateOutlierProducts(bool isHalaal, bool noShakes)
		{
			var menuItems = GetItems(isHalaal, noShakes);

			_tsMenu.OutlierProducts.AddRange(menuItems
											.Where(x => x.definitions?.FirstOrDefault()?.tags?.FirstOrDefault()?.Contains(MenuSections.SidesAndDips.Humanize()) == true
											&& x.definitions.Any(x => x.tags.Any(y => y.Contains(TSConstants.Default) || y.Contains(TSConstants.LoadedFries)) == true))
											.SelectMany(x => new List<Meal>
											{
												new Meal
												{
													Name = x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
													ALaCarte =  new ALaCarte 
													{
														MenuItemId = x.menuItemId,
														Name = x.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty,
														Description = x.definitions?.FirstOrDefault()?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
														ImageUrl = x.definitions?.FirstOrDefault()?.images?.FirstOrDefault()?.url ?? string.Empty,
														CondimentGroups = new CondimentsGroups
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
														Prices = x.definitions?.FirstOrDefault()?.prices?.Where(GetMenuPricingSequence(_rvcRef))
															.Select(price => new Prices
															{
																Price = price.price,
																PricingTier = price.priceSequence
															})
															.ToList() ?? new List<Prices>()
													},
												}
											})
											.ToList());
			return this;
		}

		public bool IsLowestDefaultItem(List<string> tags)
		{
			if(tags.Any() && tags is not null)
			{
				var lowestTag = tags.Where(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase))
						.OrderBy(tag => int.TryParse(tag.Substring(TSConstants.Default.Length).Trim(), out var num) ? num : int.MaxValue)
						.FirstOrDefault() ?? string.Empty;

				return tags?.Any(tag => tag.Contains(lowestTag)) ?? false;
			}

			return false;
		}

		//public ITSMenuBuilder PopulateComboMealVariants(bool isHalaal, bool noShakes)
		//{
		//	_logger.LogInformation("Populating combo meal variants...");
			
		//	var sw = Stopwatch.StartNew();
		//	var unconventionalMeals = _menuGenerationSettings.UnconventionalMeals.ToHashSet(StringComparer.OrdinalIgnoreCase);

		//	Parallel.ForEach(_tsMenu.ComboMeals, item =>
		//	{
		//		var title = CleanTitle(item.SectionTitle);
		//		var mealDefinition = _mealDefinition.TryGetValue(item.Name, out var def) ? def : new Definition();
		//		var description = mealDefinition?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
		//		var image = mealDefinition?.images?.FirstOrDefault()?.url ?? string.Empty;
		//		var mealDefaultItems = MealDefaultItems1(title.DehumanizeTo<MenuSections>()).ToHashSet(_ignoreCase);
		//		var comboGroupsList = item.ComboGroups.ToList();

		//		if (unconventionalMeals.Any(title.Contains) && !item.Name.Contains(TSConstants.VeganRoyale) || unconventionalMeals.Any(meal => meal == item.Name && !item.Name.Contains(TSConstants.VeganRoyale)))
		//		{
		//			SetDefault(item, description, image, mealDefaultItems);
		//		}
		//		else
		//		{
		//			Parallel.ForEach(_variantList, variant =>
		//			{
		//				var meal = CreateComboMeals(variant, description, image, comboGroupsList, isHalaal, noShakes);

		//				_ = meal.Name switch
		//				{
		//					TSConstants.Only => item.ALaCarte = meal,
		//					TSConstants.MediumMeal => item.MediumMeal = meal,
		//					TSConstants.LargeMeal => item.LargeMeal = meal,
		//					_ => throw new NotImplementedException("Variant does not exist.")
		//				};
		//			});
		//		}
		//	});
		
		//	Console.WriteLine($"Combo meals built in {sw.ElapsedMilliseconds}ms");
		//	_logger.LogInformation("Populating combo meal variants complete.");
		//	return this;
		//}

		public ITSMenuBuilder PopulateComboMealVariants1(bool isHalaal, bool noShakes)
		{
			var unconventionalSet = _menuGenerationSettings.UnconventionalMeals.ToHashSet(_ignoreCase);
			var sw = Stopwatch.StartNew();
			Parallel.ForEach(_tsMenu.ComboMeals, item =>
			{
				var title = CleanTitle(item.SectionTitle);
				var definition = _mealDefinition.TryGetValue(item.Name, out var def) ? def : new Definition();

				//if (IsUnconventional(title, item.Name))
				//	SetDefault(item, string.Empty, string.Empty, title);
				//else
				//	AddVariants(item, definition, isHalaal, noShakes);

			});
			Console.WriteLine($"Combo meals built in {sw.ElapsedMilliseconds}ms");

			return this;

			// Local helpers

			bool IsUnconventional(string sectionTitle, string comboName)
			{
				return unconventionalSet.Any(sectionTitle.Contains) || unconventionalSet.Contains(comboName);
			}
		}

		private static string CleanTitle(string title) => _cleanTitle.Replace(title, "").Trim();

		private Dictionary<string, Definition> GetMealDefinition()
		{
			return
				_menuResponse.menuItems
				.SelectMany(m => m.definitions)
				.Where(d => d.consumerName?.FirstOrDefault().Value is not null)
				.GroupBy(d => d.consumerName.First().Value, _ignoreCase)
				.ToDictionary(g => g.Key, g => g.First(), _ignoreCase);
		}


		private void SetDefault(ComboMeals cm, string description, string image, HashSet<string> mealDefaultItems)
		{
			cm.UnconventionalMeals.AddRange(cm.ComboGroups);

			Parallel.ForEach(cm.UnconventionalMeals, meal =>
			{
				meal.Description = description;
				meal.ImageUrl = image;

				var lowestTag = meal.ComboMealItems
					.SelectMany(item => item.Tags ?? Enumerable.Empty<string>())
					.Where(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase))
					.OrderBy(tag => int.TryParse(tag.Substring(TSConstants.Default.Length).Trim(), out var num) ? num : int.MaxValue)
					.FirstOrDefault();
			});

			bool IsDefault(ComboMealItems comboMealItem, string lowestTag, bool isTwoForDeal) =>
				mealDefaultItems.Any(defaultItem =>
							defaultItem.Contains(comboMealItem.MenuItemName)) ||
							comboMealItem.Tags.Any(tag => tag.Contains(lowestTag)
							|| isTwoForDeal);
		}

		private bool IsLowestDefaultItem(IEnumerable<ComboMealItems> comboMealItems, ComboMealItems comboMealItem)
		{
			var lowestTag = comboMealItems.Select(item => item)
				.Where(item => item.Tags is not null && item.Tags.Any(tag => tag.StartsWith(TSConstants.Default)))
				.Select(item => item.Tags.FirstOrDefault(tag => tag.StartsWith(TSConstants.Default))).FirstOrDefault();

			return !string.IsNullOrEmpty(lowestTag) && comboMealItem.Tags is not null && comboMealItem.Tags.Any(tag => tag.Contains(lowestTag));
		}


		private void AddVariants(ComboMeals cm, Definition def, bool halal, bool noShakes)
		{
			//cm.ALaCarte = CreateComboMeals(TSConstants.Only, def, cm, halal, noShakes);
			//cm.MediumMeal = CreateComboMeals(TSConstants.MediumMeal, def, cm, halal, noShakes);
			//cm.LargeMeal = CreateComboMeals(TSConstants.LargeMeal, def, cm, halal, noShakes);
		}

		private record ComboVariants
		{
			public Meal Only { get; init; }
			public Meal Medium { get; init; }
			public Meal Large { get; init; }
		}


		private List<ComboMealItems> GetComboMealSides(IEnumerable<ComboGroups> comboGroups, string groupName, bool isHalaal)
		{
			return comboGroups?.FirstOrDefault(group => group.Name.Contains(groupName))?.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
		}

		private List<ComboMealItems> GetComboMealDrinks(IEnumerable<ComboGroups> comboGroups, string groupName, bool noShakes)
		{
			return comboGroups?.FirstOrDefault(group => group.Name.Contains(groupName))?.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
		}

		private List<ComboMealItems> FilterDrinks(IEnumerable<ComboMealItems> comboMealItems, string drinkSize) =>
			comboMealItems.Where(item => !item.MenuItemName.Contains(drinkSize) && item.Tags.Count() > 1).ToList();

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
			var mealDefaultItems = MealDefaultItems(section.DehumanizeTo<MenuSections>());
			Parallel.ForEach(comboMeals.UnconventionalMeals, meal =>
			{		
				meal.Description = mealDefinition?.consumerDescription?.FirstOrDefault().Value ?? string.Empty;
				meal.ImageUrl = mealDefinition?.images?.FirstOrDefault()?.url ?? string.Empty;
				
				Parallel.ForEach(meal.ComboMealItems, comboMealItem =>
				{
					comboMealItem.IsDefault = mealDefaultItems.Any(defaultItem =>
							defaultItem.Contains(comboMealItem.MenuItemName)) ||
							IsLowestDefaultItem(meal.ComboMealItems, comboMealItem);
				});
			});
		}


		private IEnumerable<string> MealDefaultItems(MenuSections s) => s switch
		{
			MenuSections.FamilyMeals => _menuGenerationSettings.KingSizeComboDefaultItems,
			MenuSections.KidsJuniorMeals => _menuGenerationSettings.KingJrDefaultItems,
			_ => Array.Empty<string>()
		};

		private List<string> MealDefaultItems1(MenuSections section)
		{
			return section switch
			{
				MenuSections.FamilyMeals => _menuGenerationSettings.KingSizeComboDefaultItems,
				MenuSections.KidsJuniorMeals => _menuGenerationSettings.KingJrDefaultItems,
				_ => new List<string>()
			};
		}

		private Meal CreateComboMeals1(string variantName, Definition mealDefinition, ComboMeals comboMeal, bool isHalaal, bool noShakes)
		{
			var sides = GetComboMealSides(comboMeal.ComboGroups.ToList(), TSConstants.Sides, isHalaal);
			var drinks = GetComboMealDrinks(comboMeal.ComboGroups.ToList(), TSConstants.Drinks, noShakes);
			var mainItem = comboMeal.ComboGroups.FirstOrDefault()?.ComboMealItems.FirstOrDefault();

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
					Description = mealDefinition?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
					ImageUrl = mealDefinition?.images?.FirstOrDefault()?.url ?? string.Empty,
				},
				Sides = sides.Any() && sides is not null ? sides.Where(side => GetVariantSides(variantName).Contains(side.MenuItemName))
							 .Select(sideItem => new Sides
							 {
								 GroupName = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides))?.Name ?? TSConstants.Sides,
								 Name = sideItem.MenuItemName,
								 MenuItemId = sideItem.MenuRefId,
								 Prices = sideItem.ComboPrices.ToList(),
								 ImageUrl = sideItem.ImageUrl,
								 IsDefault = sideItem.Tags?.Any(tag => tag.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? false
							 }).ToList() : new List<Sides>(),
				Drinks = drinks.Any() && drinks is not null ? FilterDrinks(drinks, GetDrinkSize(variantName)).Select(drink => new Drinks
				{
					GroupName = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks))?.Name ?? TSConstants.Drinks,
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

		private Meal CreateComboMeals2(string variantName, Definition mealDefinition, ComboMeals comboMeal, bool isHalaal, bool noShakes)
		{
			var comboGroups = comboMeal.ComboGroups;
			var sidesGroupName = comboGroups.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides))?.Name ?? TSConstants.Sides;
			var drinksGroupName = comboGroups.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks))?.Name ?? TSConstants.Drinks;

			var sides = GetComboMealSides(comboGroups, TSConstants.Sides, isHalaal);
			var drinks = GetComboMealDrinks(comboGroups, TSConstants.Drinks, noShakes);
			var mainItem = comboGroups.FirstOrDefault()?.ComboMealItems?.FirstOrDefault();

			var variantSides = GetVariantSides(variantName).ToHashSet(StringComparer.OrdinalIgnoreCase);
			var drinkSize = GetDrinkSize(variantName);
			var filteredDrinks = drinks.Any() && drinks is not null ? FilterDrinks(drinks, drinkSize) : new List<ComboMealItems>();

			return new Meal
			{
				Name = variantName,
				Id = comboGroups.FirstOrDefault()?.ComboMealId,
				ALaCarte = new ALaCarte
				{
					Name = mainItem.MenuItemName,
					MenuItemId = mainItem.MenuRefId,
					CondimentGroups = mainItem.CondimentsGroups,
					Prices = mainItem.ComboPrices.ToList(),
					Description = mealDefinition?.consumerDescription?.FirstOrDefault().Value ?? string.Empty,
					ImageUrl = mealDefinition?.images?.FirstOrDefault()?.url ?? string.Empty
				},
				Sides = sides?.Where(side => variantSides.Contains(side.MenuItemName))
					.Select(side => new Sides
					{
						GroupName = sidesGroupName,
						Name = side.MenuItemName,
						MenuItemId = side.MenuRefId,
						Prices = side.ComboPrices.ToList(),
						ImageUrl = side.ImageUrl,
						IsDefault = side.Tags?.Any(t => t.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? false
					}).ToList() ?? new List<Sides>(),

				Drinks = filteredDrinks
					.Select(drink => new Drinks
					{
						GroupName = drinksGroupName,
						Name = drink.MenuItemName,
						MenuItemId = drink.MenuRefId,
						Prices = drink.ComboPrices.ToList(),
						ImageUrl = drink.ImageUrl,
						IsDefault = drink.Tags?.Any(t => t.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? false,
						DrinkType = drink.Tags?.FirstOrDefault(t => !t.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? MenuSections.HotBeverages.Humanize(),
						DrinkTags = drink.Tags ?? new List<string>()
					}).ToList() ?? new List<Drinks>()
			};
		}

		private Meal CreateComboMeals(string variantName, string description, string image, List<ComboGroups> comboGroups, bool isHalaal, bool noShakes)
		{
			var sidesGroup = comboGroups.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides));
			var drinksGroup = comboGroups.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks));

			var sidesGroupName = sidesGroup?.Name ?? TSConstants.Sides;
			var drinksGroupName = drinksGroup?.Name ?? TSConstants.Drinks;

			var sides = sidesGroup?.ComboMealItems ?? new List<ComboMealItems>();
			var drinks = drinksGroup?.ComboMealItems ?? new List<ComboMealItems>();
			var mainItem = comboGroups.FirstOrDefault()?.ComboMealItems?.FirstOrDefault();

			var variantSidesSet = GetVariantSides(variantName).ToHashSet(StringComparer.OrdinalIgnoreCase);
			var drinkSize = GetDrinkSize(variantName);
			var filteredDrinks = FilterDrinks(drinks, drinkSize);

			return new Meal
			{
				Name = variantName,
				Id = comboGroups.FirstOrDefault()?.ComboMealId ?? string.Empty,
				ALaCarte = new ALaCarte
				{
					Name = mainItem?.MenuItemName ?? string.Empty,
					MenuItemId = mainItem?.MenuRefId ?? string.Empty,
					CondimentGroups = mainItem?.CondimentsGroups ?? new(),
					Prices = mainItem?.ComboPrices?.ToList() ?? new(),
					Description = description,
					ImageUrl = image
				},
				Sides = sides
					.Where(side => variantSidesSet.Contains(side.MenuItemName))
					.Select(side => new Sides
					{
						GroupName = sidesGroupName,
						Name = side.MenuItemName,
						MenuItemId = side.MenuRefId,
						Prices = side.ComboPrices?.ToList() ?? new(),
						ImageUrl = side.ImageUrl,
						IsDefault = side.Tags?.Any(t => t.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? false,
						CondimentGroups = side.CondimentsGroups
					}).ToList(),

				Drinks = filteredDrinks.Select(drink => new Drinks
				{
					GroupName = drinksGroupName,
					Name = drink.MenuItemName,
					MenuItemId = drink.MenuRefId,
					Prices = drink.ComboPrices?.ToList() ?? new(),
					ImageUrl = drink.ImageUrl,
					IsDefault = drink.Tags?.Any(t => t.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? false,
					DrinkType = drink.Tags?.FirstOrDefault(t => !t.Contains(TSConstants.Default, StringComparison.OrdinalIgnoreCase)) ?? MenuSections.HotBeverages.Humanize(),
					DrinkTags = drink.Tags ?? new()
				}).ToList()
			};
		}




		private List<ComboMeal> RemoveBaconMeals(bool isHalaal)
		{
			return isHalaal
				? _menuResponse.comboMeals.Where(meal => !meal.name.Contains(TSConstants.Bacon)).ToList()
				: _menuResponse.comboMeals;
		}

		private List<MenuItem> RemoveBaconSideMeals(bool isHalaal)
		{
			return isHalaal
				? _menuResponse.menuItems
					.Where(meal =>
						!(meal.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value
							?.Contains(TSConstants.Bacon) ?? false))
					.ToList()
				: _menuResponse.menuItems;
		}


		private List<MenuItem> GetItems(bool isHalaal, bool noShakes)
		{
			return _menuResponse.menuItems.Where(item =>
			{
				var name = item.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value ?? string.Empty;

				var containsBacon = isHalaal && name.Contains(TSConstants.Bacon, StringComparison.OrdinalIgnoreCase);
				var containsShake = noShakes && name.Contains(TSConstants.Shakes, StringComparison.OrdinalIgnoreCase);

				return !containsBacon && !containsShake;
			}).ToList();
		}

		private List<MenuItem> RemoveBaconItems(string menuItemRef, bool isHalaal)
		{
			if (!isHalaal)
				return _menuResponse.menuItems ?? new List<MenuItem>();

			return _menuResponse.menuItems?
				.Where(item => !(item?.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value?.Contains(TSConstants.Bacon) ?? false)).ToList() ?? new List<MenuItem>();
		}

		private List<MenuItem> RemoveShakes(List<MenuItem> menuItems, bool noShakes)
		{
			if (!noShakes)
				return menuItems ?? new List<MenuItem>();

			return menuItems?
				.Where(item =>
					!(item?.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value?.ToLower().Contains(TSConstants.Shakes) ?? false)
				)
				.ToList() ?? new List<MenuItem>();
		}


		private List<CondimentItem> RemoveBaconCondiments(bool isHalaal)
		{
			return isHalaal
				? _menuResponse.condimentItems.Where(condiment => !condiment?.definitions?.FirstOrDefault()?.consumerName?.FirstOrDefault().Value.Contains(TSConstants.Bacon) ?? false).ToList()
				: _menuResponse.condimentItems;
		}

		private bool IsDessertItem(List<string> tags) =>
			tags.Any(tag => tag.Contains(MenuSections.Desserts.Humanize()) && !tag.Contains(MenuSections.Shakes.Humanize())) == true;

		private bool IsShakeItem(List<string> tags) =>
			tags.Any(tag => tag.Contains(MenuSections.Desserts.Humanize()) && tag.Contains(MenuSections.Shakes.Humanize())) == true;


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

		public bool IsMenuResponseValid() => _menuResponse is not null && _menuResponse.menuItems.Any() && _menuResponse.comboMeals.Any();
		public List<Section> BuildMenuSections() => _tsMenu.Sections;
		public TSMenu Build() => _tsMenu;
	}
}
