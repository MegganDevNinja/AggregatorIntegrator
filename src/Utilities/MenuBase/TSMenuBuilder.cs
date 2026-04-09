using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using Utilities.Interfaces;
using static Utilities.Enums;

namespace Utilities.MenuBase
{
	public class TSMenuBuilder : ITSMenuBuilder
	{
		private readonly ILogger<TSMenuBuilder> _logger;
		private readonly TransactionService _transactionService;
		private readonly MenuGenerationSettings _settings;
		private TSMenu _tsMenu = new();
		private MenuResponse _menuResponse = new();
		private string _rvcRef;
		private ConcurrentDictionary<string, Result<MenuResponse>> _cachedMenuResponse = new();


		public TSMenuBuilder(TransactionService transactionService, ILogger<TSMenuBuilder> logger, IOptions<MenuGenerationSettings> settings)
		{
			_logger = logger;
			_transactionService = transactionService;
			_settings = settings.Value;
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
			_logger.LogInformation("Populating TS menu sections. . .");

			var comboMeals = RemoveDesserts(rvcRef);
			comboMeals = RemoveShakes(noShakes);

			var menuSections = (comboMeals ?? [])
				.GroupBy(GetSectionTag)
				.OrderByDescending(g => g.Key?.StartsWith("01"))
				.ThenBy(g => g.Key?.Split(TSConstants.TagSplit)[1]);

			string? GetSectionTag(TSComboMeals meal)
			{
				var tags = meal.Tags ?? [];

				return tags switch
				{
					_ when tags.Any(t => t.Contains("Shake")) => tags.FirstOrDefault(t => t.StartsWith("02")),
					_ when tags.Any(t => t.Contains("Breakfast")) => tags.LastOrDefault(t => t.StartsWith("01")),
					_ => tags.FirstOrDefault(t => t.StartsWith("01"))
				};
			}

			var limitedMenuItems = new List<TSComboMeals>();
			var orderIndex = 1;
			foreach (var section in menuSections?.Where(sectionKey => sectionKey.Key is not null) ?? Enumerable.Empty<IGrouping<string, TSComboMeals>>())
			{
				if (section.Any(item => item.Tags.Any(tag => tag.Contains(TSConstants.Limited))) && rvcRef == TSConstants.MrDRevenueCentre)
				{
					var limitedItems = section.Where(item => item.Tags.Any(tag => tag.Contains(TSConstants.Limited))).ToList();

					limitedMenuItems.AddRange(limitedItems);
				}

				var orderedMeals = section
					.OrderByDescending(sec => sec.HasLevel3Tag)
					.ThenBy(sec => sec.Level3Tag)
					.ToList();

				_tsMenu?.Sections.Add(new Section
				{
					OrderIndex = orderIndex++,
					Title = section?.Key ?? string.Empty,
					ComboMeals = orderedMeals?.Where(name => noShakes ? !name.Name.Contains("Shake") : !string.IsNullOrEmpty(name.Name)).ToList() ?? new List<TSComboMeals>()
				});
			}

			/// Add Limited menu section
			if (rvcRef == TSConstants.MrDRevenueCentre)
			{
				_tsMenu?.Sections.Add(new Section
				{
					OrderIndex = 31,
					Title = MenuSections.Limited.Humanize(),
					ComboMeals = limitedMenuItems
				});
			}

			_logger.LogInformation("Populating of menu sections complete. . .");

			return this;
		}

		private List<TSComboMeals> RemoveDesserts(string rvcRef)
		{
			return rvcRef != TSConstants.KioskRevenueCentre
								? _tsMenu.TSComboMeals.Where(meal => !IsDessert(meal?.Tags)).ToList()
								: _tsMenu.TSComboMeals ?? new List<TSComboMeals>();
		}

		private List<TSComboMeals> RemoveShakes(bool noShakes)
		{
			if (!noShakes)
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
										menuItem.familyGroupRef,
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
												}).ToList() ?? new List<Prices>(),
											AlaCarteItemPrices = def?.prices?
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
						Tags = meal.Definition?.tags ?? new List<string>(),
						FamilyGroupRef = meal.familyGroupRef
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
												menuItem.familyGroupRef == 1013 && definition.tags?.Any(tag => tag.Contains(TSConstants.Fries)) == true
												|| menuItem.familyGroupRef == 1015 && definition.tags?.Any(tag => tag.Contains(TSConstants.DipsAndSauces)) == true
							|| _settings.MiscItems.Contains(menuItem.menuItemId)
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

		public bool IsLowestDefaultItem(List<string> tags)
		{
			if (tags.Any() && tags is not null)
			{
				var lowestTag = tags.Where(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase))
						.OrderBy(tag => int.TryParse(tag.Substring(TSConstants.Default.Length).Trim(), out var num) ? num : int.MaxValue)
						.FirstOrDefault() ?? string.Empty;

				return tags?.Any(tag => tag.Contains(lowestTag)) ?? false;
			}

			return false;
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

		private static bool IsDessert(List<string> tags) =>
				tags is not null
				&& tags.Any(t => t.Contains(MenuSections.Desserts.Humanize(), StringComparison.OrdinalIgnoreCase))
				&& !tags.Any(t => t.Contains(MenuSections.Shakes.Humanize(), StringComparison.OrdinalIgnoreCase));


		private bool IsShakeItem(List<string> tags) =>
			tags.Any(tag => tag.Contains(MenuSections.Desserts.Humanize()) && tag.Contains(MenuSections.Shakes.Humanize())) == true;

		public TSMenu Build() => _tsMenu;
	}
}
