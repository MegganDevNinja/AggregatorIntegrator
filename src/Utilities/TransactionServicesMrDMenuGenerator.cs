using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using AngleSharp.Common;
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
using Utilities.Models;
using Utilities.Services;
using static Utilities.Enums;
using Addon = MrD.Menu.Addon;
using AddonItem = MrD.Menu.AddonItem;
using AddOnReference = MrD.Menu.AddOnReference;
using Availability = MrD.Menu.Availability;
using Item = MrD.Menu.Item;
using Option = MrD.Menu.Option;
using Section = MrD.Menu.Section;

namespace Utilities
{
	public class TransactionServicesMrDMenuGenerator : TSMenuBase
	{
		private readonly MrDRSSPService _mrdService;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly TransactionService _service;
		private readonly ITokenService _tokenService;
		private readonly IBlobClientService _blobService;
		private readonly ITSAuthenticationService _tsAuthenticationService;
		private readonly ITSMenuBuilder _menuBuilder;
		private readonly IMenuGeneratorBuilder _menuGeneratorBuilder;
		private readonly TSSignInService _signInService;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private bool _noShakes;
		private bool _halaal;

		private MrDMenu _mrdMenu = new MrDMenu();


		public TransactionServicesMrDMenuGenerator(ILogger<TransactionServicesMrDMenuGenerator> logger, TransactionService transactionService, MrDRSSPService mrdService, IOptions<MenuGenerationSettings> menuGenerationSettings, 
			ITokenService tokenService, IBlobClientService blobClientService, TSSignInService signInService, ITSAuthenticationService tsAuthenticationService,
			ITSMenuBuilder menuBuilder, IMenuGeneratorBuilder menuGeneratorBuilder) : base(logger, transactionService, menuBuilder, menuGeneratorBuilder)
		{
			_mrdService = mrdService;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
			_tokenService = tokenService;
			_blobService = blobClientService;
			_signInService = signInService;
			_tsAuthenticationService = tsAuthenticationService;
			_menuBuilder = menuBuilder;
			_menuGeneratorBuilder = menuGeneratorBuilder;
		}

		public async Task MenuGenerator()
		{
			var menuResponseList = new List<MenuResponseModel>();
			var cachedMenus = new ConcurrentDictionary<string, Result<ITSMenuBuilder>>();
			var tasks = new List<Task>();

			foreach(var detail in _menuGenerationSettings.MrD.TSMenuDetail)
			{
				tasks.Add(ProcessMenuDetail(cachedMenus, detail, menuResponseList));
			}

            
            Parallel.ForEach(_menuGenerationSettings.MrD.TSMenuDetail, async (detail, cancellationToken) =>
            {
                await ProcessMenuDetail(cachedMenus, detail, menuResponseList);
            });
         
			//await Task.WhenAll(tasks);

			_logger.LogInformation(JsonConvert.SerializeObject(menuResponseList));
			
		}

		public async Task ProcessMenuDetail(ConcurrentDictionary<string, Result<ITSMenuBuilder>> cachedMenus, TSMenuDetail detail, List<MenuResponseModel> menuResponseList)
		{
			if (!cachedMenus.ContainsKey(detail.StoreId))
			{
				var tsMenu = await GetMenuAsync(detail.StoreId, TSConstants.MrDRevenueCentre);

				cachedMenus.TryAdd(detail.StoreId, tsMenu);
			}

			_mrdMenu = new MrDMenu();
			IsHalaalMenu(detail.MenuType);
			_noShakes = IncludeShakes(detail.MenuType);
			var customBuiltMenu = BuildMenuAsync(cachedMenus[detail.StoreId], TSConstants.UberEatsRevenueCentre);

			var menu = PopulateMrDMenu(customBuiltMenu, detail.MenuType);
			await UploadMenu(menu, menuResponseList);
		}

		private async Task<List<MenuResponseModel>> UploadMenu(MrDMenu menu, List<MenuResponseModel> menuResponseList)
		{
			//var menujson = JsonConvert.SerializeObject(menu);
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
			bool kingValueAddonsCreated = false;
			bool kingJrAddonsCreated = false;
			bool addonSectionCreated = false;
			var variantIdDictionary = new Dictionary<string, int>();
			var standardMealAddons = new List<AddOnReference>();
			var kingValueMealAddons = new List<AddOnReference>();
			var kingJuniorAddons = new List<AddOnReference>();

			var addons = new List<AddOnReference>();

			tsMenu = _menuGeneratorBuilder
				.InjectPopulatedMenu(tsMenu)
				.ConfigureShakes(_noShakes)
				.BuildMenu();

			foreach (var section in tsMenu.Sections.OrderBy(x => x.Title).Where(x => !TSConstants.ExcludedSections.Any(y => x.Title.Contains(y))))
			{
				var menuSection = new Section() { name = section.StrippedTitle, sku = _uniqueNumberGenerator.Next().ToString() };
				var addonSections = new List<Section>();

				var sectionMeals = _menuGeneratorBuilder.GetSectionItems(section)
				.FormatSectionItems(section)
				.BuildItems();

				foreach(var meal in sectionMeals)
				{
					var comboMeals = meal.OfType<ComboMeals>().ToList();
					var drinks = meal.OfType<Drinks>();

					UnconventionalMeal = comboMeals?.FirstOrDefault()?.UnconventionalMeals.Any() ?? false;

					if (comboMeals.Any())
					{
						foreach (var comboMeal in comboMeals)
						{
							//if (!UnconventionalMeal)
							//{
								var variants = PopulateVariants(comboMeal);
								if (!addonSectionCreated)
								{
									addons = PopulateAddons(ref addonSectionCreated, addons, variants);
									addonSections = GenerateAddonSection(ref addonSectionCreated, variantIdDictionary, variants, section.StrippedTitle);
								}
								GenerateMenuSectionItems(menuSection, featuredItems, addons, comboMeal, variants);
							//}
							//else
							//{
								//UnconventionalMealSectionItems(menuSection, featuredItems, meal.Key, comboMeal.UnconventionalMeals);
							//}
						}

						addonSections.ForEach(section =>
						{
							if (section.items.Any())
							{
								_mrdMenu.sections.Add(section);
								_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
							}
						});
					}
				}


			//	switch (section.StrippedTitle.DehumanizeTo<MenuSections>())
			//	{
			//		case MenuSections.Whoppers:
			//		case MenuSections.BeefBurgers: 
			//		case MenuSections.ChickenBurgers:
			//		case MenuSections.SidesAndDips:
			//		case MenuSections.NewOnTheMenu:
			//		case MenuSections.Favourites:
						//ComboMealGeneration(tsMenu, section, menuSection, featuredItems, ref addonSectionCreated, variantIdDictionary, standardMealAddons); 
			//			break;
			//		case MenuSections.FamilyMeals: 
						//FamilyMealGeneration(tsMenu, section, menuSection, featuredItems); 
			//			break;
			//		case MenuSections.KingsChicken:
			//		case MenuSections.KingValueMeals:
			//			KingBoxMealGeneration(tsMenu, section, menuSection, featuredItems, ref kingValueAddonsCreated, kingValueMealAddons); 
			//			break;
			//		case MenuSections.KidsJuniorMeals:
						//KidsMealGeneration(tsMenu, section, menuSection, featuredItems, ref kingJrAddonsCreated, kingJuniorAddons); 
			//			break;
			//		case MenuSections.Beverages: 
			//			BeveragesGeneration(tsMenu, section, menuSection, featuredItems); 
			//			break;
			//		default: break;
			//	};

			}

			foreach (var option in _mrdMenu.options)
			{
				if (!option.items.Any())
				{
					Console.WriteLine($"Option: {option} item is empty");
				}
			}

			//SetDisplay Order
			_mrdMenu.sections.ForEach(x => x.orderindex = TSConstants.MrDDisplayOrder.FirstOrDefault(y => y.Value == x.name).Key);
			_mrdMenu.sections = _mrdMenu.sections.OrderBy(x => x.orderindex).ToList();

			return _mrdMenu;
		}

		private static List<Meal> PopulateVariants(ComboMeals? comboMeal)
		{
			return new List<Meal>
				{
					comboMeal?.ALaCarte ?? new Meal(),
					comboMeal?.MediumMeal ?? new Meal(),
					comboMeal?.LargeMeal ?? new Meal()
				};
		}

		private List<AddOnReference> PopulateAddons(ref bool addonSectionCreated, List<AddOnReference> addons, List<Meal> comboMeal)
		{
			if (!addonSectionCreated)
			{
				addons.AddRange(comboMeal
					.Where(variant => variant.Sides is not null && variant.Sides.Any())
					.SelectMany(variant => CreateStandardMealAddon(variant.Sides, m => _mrdMenu.addons.Add(m), variant.Name))
					.ToList());
			}

			return addons;
		}

		private void BeveragesGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems)
		{
			PopulateColdBeverages(tsMenu, menuSection, featuredItems);

			PopulateEspressoBeverages(tsMenu, featuredItems);

			PopulateShakes(tsMenu, featuredItems);
		}

		private void PopulateShakes(TSMenu tsMenu, Dictionary<int, string> featuredItems)
		{
			if (!_noShakes)
			{
				var shakeMenuSection = new Section() { name = "Shakes", sku = _uniqueNumberGenerator.Next().ToString() };
				var shakes = tsMenu.Beverages
							.Where(x => x.DrinkTags.Any(y => y.Contains("Shakes")))
							.GroupBy(x => TSConstants.BeverageExclusions.Replace(x.Name, "").Trim());

				foreach (var drink in shakes.Where(x => x.Key is not null))
				{
					var shakeId = _uniqueNumberGenerator.Next();
					FeaturedItemCheck(drink.Key, shakeId, featuredItems);

					shakeMenuSection.items.Add(new Item
					{
						name = drink.Key,
						id = shakeId,
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = drink.FirstOrDefault()?.ImageUrl,
						visible = true,
						description = drink.FirstOrDefault()?.Description,
						variants = drink.Select(x => new MrD.Menu.Variant
						{
							name = !x.Name.Contains(drink.Key) ? $"{drink.Key} {x.Name}" : $"{x.Name}",
							id = _uniqueNumberGenerator.Next(),
							price = x.Prices.Any() ? (float)x.Prices.FirstOrDefault()?.Price : (float)0.00,
							sku = $"{x.MenuItemId} : {x.Prices.FirstOrDefault()?.Price}",
						}).ToList()
					});
				}

				AddMenuSection(shakeMenuSection);
			}
		}

		private void PopulateEspressoBeverages(TSMenu tsMenu, Dictionary<int, string> featuredItems)
		{
			var espressoBeverages = tsMenu.Beverages
										.Where(x => x.DrinkTags.Any(y => y.Contains("Hot Beverages"))
										 && !TSConstants.ExcludedEspressoBeverages.Any(x.Name.Contains))
										.GroupBy(x => TSConstants.BeverageExclusions.Replace(x.Name, "").Trim());

			if (espressoBeverages.Any())
			{
				var espressoBeveragesSection = new Section() { name = "Espresso Beverages", sku = _uniqueNumberGenerator.Next().ToString() };

				foreach (var beverage in espressoBeverages.Where(x => x.Key is not null))
				{
					var espressoId = _uniqueNumberGenerator.Next();
					FeaturedItemCheck(beverage.Key, espressoId, featuredItems);

					espressoBeveragesSection.items.Add(new Item
					{
						name = beverage.Key,
						id = espressoId,
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = beverage.FirstOrDefault()?.ImageUrl,
						visible = true,
						description = beverage.FirstOrDefault()?.Description,
						variants = beverage.Select(x => new MrD.Menu.Variant
						{
							name = !x.Name.Contains(beverage.Key) ? $"{beverage.Key} {x.Name}" : $"{x.Name}",
							id = _uniqueNumberGenerator.Next(),
							price = x.Prices.Any() ? (float)x.Prices.FirstOrDefault()?.Price : (float)0.00,
							sku = $"{x.MenuItemId} : {x.Prices.FirstOrDefault()?.Price}",
						}).ToList()
					});
				}

				AddMenuSection(espressoBeveragesSection);
			}
		}

		private void PopulateColdBeverages(TSMenu tsMenu, Section menuSection, Dictionary<int, string> featuredItems)
		{
			var coldBeverages = tsMenu.Beverages
										.Where(x => x.DrinkTags.Any(y => y.Contains("Cold Beverages"))
										&& !x.Name.Contains("Float"))
										.GroupBy(x => TSConstants.BeverageExclusions.Replace(x.Name, "").Trim());


			if (coldBeverages.Any())
			{
				foreach (var drink in coldBeverages.Where(x => x.Key is not null))
				{
					var itemId = _uniqueNumberGenerator.Next();
					FeaturedItemCheck(drink.Key, itemId, featuredItems);

					menuSection.items.Add(new Item
					{
						name = drink.Key,
						id = itemId,
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = drink.FirstOrDefault()?.ImageUrl,
						visible = true,
						description = drink.FirstOrDefault()?.Description,
						variants = drink.Select(x => new MrD.Menu.Variant
						{
							name = !x.Name.Contains(drink.Key) ? $"{drink.Key} {x.Name}" : $"{x.Name}",
							id = _uniqueNumberGenerator.Next(),
							price = x.Prices.Any() ? (float)x.Prices.FirstOrDefault()?.Price : (float)0.00,
							sku = $"{x.MenuItemId} : {x.Prices.FirstOrDefault()?.Price}",
						}).ToList()
					});
				}

				AddMenuSection(menuSection);
			}
		}

		private void KidsMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems,
			ref bool kingJrAddonsCreated, List<AddOnReference> kingJrAddons)
		{
			var groupedKidsJuniorMeals = tsMenu.ComboMeals
										.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KidsJuniorMeals.Any())
										.SelectMany(x => new[] { x.KidsJuniorMeals },
													 (x, meal) => new { x.Name, Meal = meal })
										.ToLookup(
											x => x.Name,
											x => x.Meal
										);

			if (groupedKidsJuniorMeals.Any())
			{
				var addOnSection = CreateAddOnSection(section.StrippedTitle);
				var variantIdDictionary = new Dictionary<string, int>();
				foreach (var meal in groupedKidsJuniorMeals.Where(x => x.Key is not null))
				{
					var kidMealsFlattened = meal.SelectMany(x => x).Where(x => !x.Name.Contains(TSConstants.SidesKingJr)).ToList();
					var itemId = _uniqueNumberGenerator.Next();
					FeaturedItemCheck(meal.Key, itemId, featuredItems);

					if(!kingJrAddonsCreated)
					{
						kingJrAddons.AddRange(meal
							.Where(variant => variant?.FirstOrDefault(side => side.Name.Contains(TSConstants.Small)) is not null)
							.SelectMany(variant => CreateKingJuniorAddons(variant?.FirstOrDefault(side => side.Name.Contains(TSConstants.Sides)), (m) => _mrdMenu.addons.Add(m)))
							.ToList());
					}

					menuSection.items.Add(new Item
					{
						name = meal.Key.Replace("Meal", ""),
						id = itemId,
						sku = _uniqueNumberGenerator.Next().ToString(),
						description = meal.FirstOrDefault()?.FirstOrDefault()?.Description,
						visible = true,
						image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						variants = meal.Select(x => new MrD.Menu.Variant
						{
							name = meal.Key,
							id = _uniqueNumberGenerator.Next(),
							price = (float)AltenrativeMainItemPricing(x),
							sku = $"{x.FirstOrDefault()?.ComboMealId} - {x.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.MenuRefId} " +
							$": {x.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.ComboPrices.FirstOrDefault()?.Price}",
							options = CreateKidsMealOption(kidMealsFlattened, (m) => _mrdMenu.options.Add(m)),
							addons = kingJrAddons
						}).ToList()
					});

					if (!kingJrAddonsCreated)
					{
						foreach (var comboGroup in meal.SelectMany(x => x).Where(x => x.Name.Contains(TSConstants.Sides)))
						{
							if (comboGroup.ComboMealItems.Any())
							{
								addOnSection.items.Add(new Item
								{
									name = comboGroup.ComboMealItems?.FirstOrDefault()?.MenuItemName,
									id = _uniqueNumberGenerator.Next(),
									sku = _uniqueNumberGenerator.Next().ToString(),
									visible = true,
									variants = comboGroup.ComboMealItems.Select(side =>
									{
										var variantID = _uniqueNumberGenerator.Next();
										variantIdDictionary.TryAdd(side.MenuRefId, variantID);

										return new MrD.Menu.Variant
										{
											name = side.MenuItemName,
											id = variantID,
											price = (int)Math.Truncate(side.ComboPrices.FirstOrDefault().Price),
											sku = side?.MenuRefId,
											options = CreateSideAddOnVariantOption(side.CondimentsGroups, (m) => _mrdMenu.options.Add(m)),
											visible = true
										};
									}).ToList()
								});
							}
						}

						kingJrAddonsCreated = true;
					}

					_mrdMenu.addons.LastOrDefault(x => x.name.Contains(TSConstants.SmallFries))?.items.ForEach(item =>
					{
						variantIdDictionary.TryGetValue(item.sku.Split(":")[0].Trim(), out var newValue);
						if (newValue != 0)
						{
							item.variant_id = newValue;
						}
					});
				}

				AddMenuSection(menuSection);
				if (addOnSection.items.Any())
				{
					_mrdMenu.sections.Add(addOnSection);
					_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}
			}

		}

		private void KingBoxMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems,
			ref bool kingValueAddonsCreated, List<AddOnReference> kingValueAddons = default!)
		{
			var groupedKingBoxComboMeals = tsMenu.ComboMeals
											.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KingBoxMeals.Any())
											.SelectMany(x => new[] { x.KingBoxMeals },
														 (x, meal) => new { x.Name, Meal = meal })
											.ToLookup(
												x => x.Name,
												x => x.Meal
											);

			if (section?.StrippedTitle == KioskMenuSections.KingValueMeals.Humanize())
			{
				groupedKingBoxComboMeals = tsMenu.ComboMeals
											.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KingValueMeals.Any())
											.SelectMany(x => new[] { x.KingValueMeals },
														 (x, meal) => new { x.Name, Meal = meal })
											.ToLookup(
												x => x.Name,
												x => x.Meal
											);
			}

			if (groupedKingBoxComboMeals.Any())
			{
				var addOnSection = CreateAddOnSection(section.StrippedTitle);
				
				foreach (var meal in groupedKingBoxComboMeals.Where(x => x.Key is not null))
				{
					if (!kingValueAddonsCreated)
					{
						kingValueAddons.AddRange(meal
							.Where(variant => variant?.FirstOrDefault(side => side.Name.Contains(TSConstants.Fries)) is not null)
							.SelectMany(variant => CreateKingBoxAddons(variant?.FirstOrDefault(side => side.Name.Contains(TSConstants.Fries)), (m) => _mrdMenu.addons.Add(m)))
							.ToList());
					}

					var variantIdDictionary = new Dictionary<string, int>();
					var itemId = _uniqueNumberGenerator.Next();
					FeaturedItemCheck(meal.Key, itemId, featuredItems);

					menuSection.items.Add(new Item
					{
						name = meal.Key.Replace("Meal", ""),
						id = itemId,
						sku = _uniqueNumberGenerator.Next().ToString(),
						description = meal.FirstOrDefault()?.FirstOrDefault()?.Description,
						visible = true,
						image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						variants = meal.Select(x => new MrD.Menu.Variant
						{
							name = meal.Key,
							id = _uniqueNumberGenerator.Next(),
							price = (float)AltenrativeMainItemPricing(x),
							sku = $"{x.FirstOrDefault()?.ComboMealId} - {x.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.MenuRefId} " +
							$": {x.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.Price}",
							options = CreateKingBoxMealOption(x, (m) => _mrdMenu.options.Add(m)),
							addons = kingValueAddons
						}).ToList()
					});

					if(menuSection.name == MenuSections.KingValueMeals.Humanize())
					{
						var kingValueId = _uniqueNumberGenerator.Next();
						FeaturedItemCheck(meal.FirstOrDefault()?.FirstOrDefault()?.Name, kingValueId, featuredItems);
						menuSection.items.Add(new Item
						{
							name = $"{meal.FirstOrDefault()?.FirstOrDefault()?.Name} Burger",
							id = kingValueId,
							sku = _uniqueNumberGenerator.Next().ToString(),
							description = meal.FirstOrDefault()?.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.Description,
							visible = true,
							image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.ImageUrl,
							variants = meal.Select(x => new MrD.Menu.Variant
							{
								name = $"{x.FirstOrDefault()?.Name} Burger",
								id = _uniqueNumberGenerator.Next(),
								price = (float)KingValueAlacartePricing(x?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()),
								sku = $"{x.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.MenuRefId} " +
								$": {x.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.AlaCarteItemPrices?.FirstOrDefault()?.Price}",
								options = KingValueAlacarteOptions(x.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.CondimentsGroups, (m) => _mrdMenu.options.Add(m))
							}).ToList()
						});
					}

					if (!kingValueAddonsCreated)
					{
						foreach (var mealGroup in meal.SelectMany(x => x).Where(x => x.Name.Contains(TSConstants.Fries)))
						{
							if (mealGroup.ComboMealItems.Any())
							{
								addOnSection.items.Add(new Item
								{
									name = mealGroup.Name.Contains(TSConstants.FriesSmall) ? TSConstants.Fries : mealGroup.Name,
									id = _uniqueNumberGenerator.Next(),
									sku = _uniqueNumberGenerator.Next().ToString(),
									visible = true,
									variants = mealGroup.ComboMealItems.Select(side =>
									{
										var variantID = _uniqueNumberGenerator.Next();
										variantIdDictionary.TryAdd(side.MenuRefId, variantID);

										return new MrD.Menu.Variant
										{
											name = side.MenuItemName,
											id = variantID,
											price = (int)Math.Truncate(side.ComboPrices.FirstOrDefault().Price),
											sku = side.MenuRefId,
											options = CreateSideAddOnVariantOption(side.CondimentsGroups, (m) => _mrdMenu.options.Add(m)),
											visible = true

										};
									}).ToList()
								});
							}
						}

						kingValueAddonsCreated = true;
					}
					
					_mrdMenu.addons.LastOrDefault(x => x.name.Contains(TSConstants.FriesSmall))?.items.ForEach(item =>
					{
						variantIdDictionary.TryGetValue(item.sku.Split(":")[0].Trim(), out var newValue);
						if (newValue != 0)
						{
							item.variant_id = newValue;
						}
					});

				}
			
				if (menuSection.name != "Chicken Burgers" && menuSection.name != "Family Meals")
				{
					AddMenuSection(menuSection);
				}

				if (addOnSection.items.Any())
				{
					_mrdMenu.sections.Add(addOnSection);
					_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}

			}
		}

		private void ComboMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems,
			ref bool addonSectionCreated, Dictionary<string, int> variantIdDictionary, List<AddOnReference> addons)
		{
			DefaultComboMeals(tsMenu, section, menuSection, featuredItems, ref addonSectionCreated, variantIdDictionary, addons);
			KingBoxMealGeneration(tsMenu, section, menuSection, featuredItems, ref addonSectionCreated);
		}

		private void DefaultComboMeals(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems,
			ref bool addonSectionCreated, Dictionary<string, int> variantIdDictionary, List<AddOnReference> addons)
		{
			
			var groupedComboMeals = section.SectionItems
						.Where(item => item.Tags != null && item.Tags.Any(tag => !tag.Contains("KingBox")) && item.Tags.Count > 1 || item.Tags.Any(tag => tag == section.Title))
						.GroupBy(item => item.Tags.FirstOrDefault(tag => tag.StartsWith("02"))
						?? item.Tags.FirstOrDefault(tag => tag == section.Title))
						.Select(meal => new
						{
							Key = meal.Key,
							OrderedItems = meal.Key == "02-02-Dunked Wings"
							? meal.Where(item => !item.ItemName.Contains("King Box"))
							.OrderBy(item => item.Tags.FirstOrDefault(tag => tag.StartsWith("03")))
							: meal.Where(item => !item.ItemName.Contains("King Box"))
						})
						.SelectMany(x => x.OrderedItems
						.Join(tsMenu.ComboMeals.Where(x => !x.FamilyCombos.Any() && !x.KingBoxMeals.Any() && !x.KidsJuniorMeals.Any()),
						section => section.ItemName,
						comboMeal => comboMeal.Name,
						(section, comboMeal) => new
						{
							section.ItemName,
							ComboMeal = comboMeal
						})
						.SelectMany(x => new[] { x.ComboMeal.ALaCarte, x.ComboMeal.MediumMeal, x.ComboMeal.LargeMeal },
						(x, meal) => new { x.ItemName, Meal = meal })
						.ToLookup(x => x.ItemName, x => x.Meal))
						.GroupBy(x => TSConstants.SideGroups.FirstOrDefault(sideGroup => x.Key.Contains(sideGroup)) ?? x.Key)
						.SelectMany(grp => grp.SelectMany(x => x.Select(item => new { grp.Key, Item = item })))
						.ToLookup(x => x.Key, x => x.Item)
						.ToList();

			if (section.StrippedTitle == MenuSections.SidesAndDips.Humanize())
			{
				var fries = tsMenu.OutlierProducts
				.GroupBy(product => TSConstants.DessertExclusions.Replace(product.Name, "").Trim())
				.ToList();
				groupedComboMeals = groupedComboMeals.Concat(fries).ToList();
			}

			var addonSections = new List<Section>();
			foreach (var meal in groupedComboMeals.Where(x => x.Key is not null))
			{
				if (!addonSectionCreated)
				{
					addons.AddRange(meal
						.Where(variant => variant.Sides is not null)
						.SelectMany(variant => CreateStandardMealAddon(variant.Sides, m => _mrdMenu.addons.Add(m), variant.Name))
						.ToList());
				}

				//GenerateMenuSectionItems(menuSection, featuredItems, addons, meal);

				//addonSectionCreated = GenerateAddonSection(addonSectionCreated, variantIdDictionary, addonSections, meal);
			}

			AddMenuSection(menuSection);
			addonSections.ForEach(section =>
			{
				if (section.items.Any())
				{
					_mrdMenu.sections.Add(section);
					_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}
			});
			
		}

		private List<Section> GenerateAddonSection(ref bool addonSectionCreated, Dictionary<string, int> variantIdDictionary, List<Meal> meal, string section)
		{
			var addonSections = new List<Section>();

				var addonSection = new Section
				{
					id = _uniqueNumberGenerator.Next(),
					sku = "No Sku",
					name = $"Addons for Sides",
					availability = new Availability
					{
						status = "hidden"
					}
				};

				addonSection.items.AddRange(meal.Where(x => x.Name != TSConstants.Only)
						.SelectMany(variant => variant.Sides.Select(side =>
						{
							var variantID = _uniqueNumberGenerator.Next();
							variantIdDictionary.TryAdd(side.MenuItemId, variantID);
							return new Item
							{
								name = side.Name,
								id = _uniqueNumberGenerator.Next(),
								sku = _uniqueNumberGenerator.Next().ToString(),
								visible = true,
								variants = new List<MrD.Menu.Variant>
										{
												new MrD.Menu.Variant
												{
													name = side.Name,
													id = variantID,
													price = (int)Math.Truncate(side.Prices.FirstOrDefault().Price),
													sku = side?.MenuItemId,
													options = CreateSideAddOnVariantOption(side.CondimentGroups, (m) => _mrdMenu.options.Add(m)),
													visible = false
												}
										}
							};
						})));

			addonSections.Add(addonSection);

			addonSectionCreated = true;
			
			_mrdMenu.addons.ForEach(x =>
			{
				x.items.ForEach(item =>
				{
					variantIdDictionary.TryGetValue(item.sku.Split(":")[0].Trim(), out var newValue);
					if (newValue != 0)
					{
						item.variant_id = newValue;
					}

				});
			});
			return addonSections;
		}

		private void GenerateMenuSectionItems(Section menuSection, Dictionary<int, string> featuredItems, List<AddOnReference> addons, ComboMeals meal, List<Meal> mealVariants)
		{
			var id = _uniqueNumberGenerator.Next();
			FeaturedItemCheck(meal.Name, id, featuredItems);
			var image = GetMainItemImage(null, meal.UnconventionalMeals.FirstOrDefault(), meal.ALaCarte.ALaCarte, null);
			var description = GetMainItemDescription(null, meal.UnconventionalMeals?.FirstOrDefault(), meal.ALaCarte.ALaCarte, null);
			var variants = PopulateVariants(mealVariants, menuSection.name, meal.UnconventionalMeals, addons);

			menuSection.items.Add(new Item
			{
				name = meal.Name.Replace("Meal", ""),
				id = id,
				sku = _uniqueNumberGenerator.Next().ToString(),
				image_url = image,
				visible = true,
				description = description,
				variants = variants
			});

			AddMenuSection(menuSection);
		}

		private List<MrD.Menu.Variant> PopulateMealVariants(List<Meal> mealVariants, List<AddOnReference> addons)
		{
			var variants = new List<MrD.Menu.Variant>();

			foreach (var meal in mealVariants.Where(variant => variant.ALaCarte is not null))
			{
				var variant = new MrD.Menu.Variant
				{
					name = meal.Name == meal.ALaCarte.Name ? meal.ALaCarte.Name : $"{meal.ALaCarte.Name} {meal.Name}",
					id = _uniqueNumberGenerator.Next(),
					price = (float)MainItemPricing(meal),
					sku = string.IsNullOrEmpty(meal.Id) ? $"{meal.ALaCarte.MenuItemId} : {meal.ALaCarte.Prices.FirstOrDefault()?.Price}"
					: $"{meal.Id} - {meal.ALaCarte.MenuItemId} : {meal.ALaCarte.Prices.FirstOrDefault()?.Price}",
					//_default = variant.Name == TSConstants.Only ? true : false,
					options = CreateVarientOption(meal, (m) => _mrdMenu.options.Add(m)),
					addons = meal.Sides is not null ? addons.Where(addon => addon.name.Contains(meal.Name.Replace("Meal", ""))).ToList() : new List<AddOnReference>()
				};

				variants.Add(variant);
			}

			return variants;
		}

		private List<MrD.Menu.Variant> PopulateUnconventionalMeals(List<ComboGroups> comboGroups, string section)
		{
			var variants = new List<MrD.Menu.Variant>();
			var options = GetOptions(comboGroups, section);
			var addons = GetAddons(comboGroups, options);
			
			foreach (var group in comboGroups)
			{
				var variant = new MrD.Menu.Variant
				{
					name = group.Name,
					id = _uniqueNumberGenerator.Next(),
					price = (float)MainFamilyMealItemPricing(comboGroups),
					sku = group?.ComboMealId,
					options = CreateFamilyMealOption(options, (m) => _mrdMenu.options.Add(m)),
					addons = CreateFamilyMealAddOn(addons, (m) => _mrdMenu.addons.Add(m)),
					visible = true
				};

				variants.Add(variant);
			}

			return variants;
		}

		private static List<ComboGroups> GetAddons(List<ComboGroups> comboGroups, List<ComboGroups> options)
		{
			return comboGroups.Except(options).ToList();
		}

		private static List<ComboGroups> GetOptions(List<ComboGroups> comboGroups, string section)
		{
			var combos = section.DehumanizeTo<MenuSections>() switch
			{
				MenuSections.FamilyMeals => comboGroups.Where(item => item.Name.Contains(TSConstants.KingDrink)).ToList(),
				MenuSections.KidsJuniorMeals => comboGroups.Where(item => !item.Name.Contains(TSConstants.Sides)).ToList(),
				_ => new List<ComboGroups>()
			};

			return combos;
		}

		//return variants;

		//menuSection.items.Add(new Item
		//{
		//	name = mealName,
		//	id = itemId,
		//	sku = _uniqueNumberGenerator.Next().ToString(),
		//	image_url = familyMeal.FirstOrDefault()?.ImageUrl,
		//	description = familyMeal.FirstOrDefault()?.Description,
		//	visible = true,
		//	variants = familyMeal.Select(x => new MrD.Menu.Variant
		//	{
		//		name = familyMeal.FirstOrDefault()?.Name,
		//		id = _uniqueNumberGenerator.Next(),
		//		price = (float)MainFamilyMealItemPricing(familyMeal),
		//		sku = x?.ComboMealId,
		//		options = CreateFamilyMealOption(options, (m) => _mrdMenu.options.Add(m)),
		//		addons = CreateFamilyMealAddOn(addOns, (m) => _mrdMenu.addons.Add(m)),
		//		visible = true
		//	}).ToList()
		//});
		//}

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

        private List<MrD.Menu.Variant> PopulateVariants(List<Meal> meals, string section, List<ComboGroups> unconventionalMeals, List<AddOnReference> addons)
        {
			return UnconventionalMeal ? PopulateUnconventionalMeals(unconventionalMeals, section) : PopulateMealVariants(meals, addons);
        }

		private void FamilyMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems)
		{
			var groupedFamilyComboMeals = tsMenu.ComboMeals
											.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.FamilyCombos.Any())
											.SelectMany(x => new[] { x.FamilyCombos },
														 (x, meal) => new { x.Name, Meal = meal })
											.ToLookup(
												x => x.Name,
												x => x.Meal
											);

			if (groupedFamilyComboMeals.Any())
			{
				var addOnSection = CreateAddOnSection(section.StrippedTitle);
				var variantIdDictionary = new Dictionary<string, int>();
				foreach (var familyMeal in groupedFamilyComboMeals.Where(x => x.Key is not null))
				{
					//Family Meals Logic

					//var addOns = UnconventionalMealSectionItems(menuSection, featuredItems, familyMeal);

					//foreach (var meal in addOns)
					//{
					//	addOnSection.items.Add(new Item
					//	{
					//		name = meal.Name,
					//		id = _uniqueNumberGenerator.Next(),
					//		sku = _uniqueNumberGenerator.Next().ToString(),
					//		visible = true,
					//		variants = meal.ComboMealItems.Select(x =>
					//		{
					//			var variantID = _uniqueNumberGenerator.Next();
					//			variantIdDictionary.TryAdd(x.MenuRefId, variantID);

					//			return new MrD.Menu.Variant
					//			{
					//				name = x.MenuItemName,
					//				id = variantID,
					//				price = (int)Math.Truncate(MainAddOnItemPricing(x)),
					//				sku = x?.MenuRefId.ToString(),
					//				options = CreateAddOnVarientOption(x, (m) => _mrdMenu.options.Add(m)),
					//				visible = true

					//			};
					//		}
					//		).ToList()

					//	});
					//}


					_mrdMenu.addons.ForEach(x =>
					{
						if (x.name.Contains(TSConstants.FriesSmall))
						{
							_mrdMenu.addons
								.Where(addon => addon.name.Contains(TSConstants.FriesSmall))
								.SelectMany(addon => addon.items)
								.ToList()
								.ForEach(item =>
								{
									if (variantIdDictionary.TryGetValue(item.sku.Split(":")[0].Trim(), out var newValue) && newValue != 0)
									{
										item.variant_id = newValue;
									}
								});
						}
						else
						{
							x.items.ForEach(item =>
							{
								variantIdDictionary.TryGetValue(item.sku.Split("--")[0].Split(":")[0].Trim(), out var newValue);
								if (newValue != 0)
								{
									item.variant_id = newValue;
								}

							});
						}

					});
				}

				AddMenuSection(menuSection);

				if (addOnSection.items.Any())
				{
					_mrdMenu.sections.Add(addOnSection);
					_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}
			}
		}

		private List<ComboGroups> UnconventionalMealSectionItems(Section menuSection, Dictionary<int, string> featuredItems, string mealName, List<ComboGroups> familyMeal)
		{
			var familyMealFlattened = familyMeal.Select(x => x);
			var options = familyMealFlattened.Where(x => x.Name.Contains("Drink")).ToList();
			var addOns = familyMealFlattened.Except(options).ToList();

			var itemId = _uniqueNumberGenerator.Next();
			FeaturedItemCheck(mealName, itemId, featuredItems);

			menuSection.items.Add(new Item
			{
				name = mealName,
				id = itemId,
				sku = _uniqueNumberGenerator.Next().ToString(),
				image_url = familyMeal.FirstOrDefault()?.ImageUrl,
				description = familyMeal.FirstOrDefault()?.Description,
				visible = true,
				variants = familyMeal.Select(x => new MrD.Menu.Variant
				{
					name = familyMeal.FirstOrDefault()?.Name,
					id = _uniqueNumberGenerator.Next(),
					price = (float)MainFamilyMealItemPricing(familyMeal),
					sku = x?.ComboMealId,
					options = CreateFamilyMealOption(options, (m) => _mrdMenu.options.Add(m)),
					addons = CreateFamilyMealAddOn(addOns, (m) => _mrdMenu.addons.Add(m)),
					visible = true
				}).ToList()
			});
			return addOns;
		}

		private void AddMenuSection(Section menuSection)
		{
			if (menuSection.items.Any())
			{
				_mrdMenu.sections.Add(menuSection);
				_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
			}
		}

		private Section CreateAddOnSection(string section)
		{
			return new Section
			{
				id = _uniqueNumberGenerator.Next(),
				sku = "No Sku",
				items = new List<Item>(),
				name = $"AddOns For {section}",
				availability = new Availability
				{
					status = "hidden"
				}
			};
		}

		private List<MrD.Menu.OptionReference> CreateVarientOption(Meal meal, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			
			var mainItemOptions = meal.ALaCarte != null ? MainItemOptions(meal.ALaCarte.CondimentGroups, null , meal.Drinks, meal.Name) : new List<Option>();
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			
			return optionList;
		}

		private List<MrD.Menu.OptionReference> CreateSideAddOnVariantOption(CondimentsGroups condimentGroups, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			var sideItemOptions = condimentGroups != null ? SideItemOptions(condimentGroups) : new List<Option>();
			sideItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(sideItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			return optionList;
		}

		private List<MrD.Menu.OptionReference> CreateAddOnVarientOption(ComboMealItems comboMeal, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			var mainItemOptions = comboMeal != null ? MainItemOptions(comboMeal.CondimentsGroups, null, null, comboMeal.MenuItemName) : new List<Option>();
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			return optionList;

		}

		private List<MrD.Menu.OptionReference> CreateFamilyMealOption(List<ComboGroups> comboGroups, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			var mainItemCheckComplete = false;
			var mainItemCount = 0;

			foreach (var item in comboGroups)
			{
				var mainItemOptions = comboGroups != null ? MainItemFamilyMealOptions(item, item.Name, ref mainItemCheckComplete, ref mainItemCount) : new List<Option>();
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			}
			return optionList;

		}

		private List<MrD.Menu.OptionReference> CreateKidsMealOption(List<ComboGroups> comboGroups, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			foreach (var item in comboGroups.Where(group => !group.Name.Contains(TSConstants.Sides)))
			{
				var mainItemOptions = !item.IsMainItem ? SideItemKidsMealOptions(item.ComboMealItems, item.Name) : MainItemKidsMealOptions(item.ComboMealItems.FirstOrDefault().CondimentsGroups, item.Name);
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			}
			return optionList;

		}

		private List<MrD.Menu.OptionReference> CreateKingBoxMealOption(List<ComboGroups> comboGroups, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			foreach (var item in comboGroups.Where(x => !x.Name.Contains(TSConstants.Fries)))
			{
				var mainItemOptions = new List<Option>();
				if (item.IsKingBoxMainItem)
				{
					mainItemOptions = MainCondimentItemKingBoxMealOptions(item.ComboMealItems.FirstOrDefault().CondimentsGroups);
				}
				else
				{
					mainItemOptions = MainItemKingBoxMealOptions(item.ComboMealItems, item.Name);
				}
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			}

			return optionList;
		}

		private List<Option> SideItemOptions(CondimentsGroups condimentGroups)
		{
			List<Option> options = new List<Option>();

			foreach (var condiments in condimentGroups.Condiments)
			{

				MrD.Menu.Option category = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.CondimentGroupRefId == 149 ? "Choose Your Dip" : condiments.Name,
					maximum_select = condiments.MaximumCount,
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.CondimentGroupRefId == 149 ? "Choose Your Dip" : condiments.Name
				};

				var filteredCondimentItems = _halaal ? condiments.CondimentRefItems.Where(item => !item.Name.Contains(TSConstants.Bacon))
					.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty)
					: condiments.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty);

				foreach (var condimentItem in filteredCondimentItems)
				{
					if (condimentItem.Prices is not null)
					{
						category.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.00,
						});
					}

				}
				options.Add(category);
			}

			return options;
		}

		private List<MrD.Menu.Option> MainItemOptions(CondimentsGroups condimentsGroups, List<Sides>? sides, List<Drinks>? drinks, string mealName, bool isFamilyMeal = false)
		{
			List<Option> options = new List<Option>();

			foreach (var condiments in condimentsGroups.Condiments)
			{

				MrD.Menu.Option category = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.CondimentRefItems.Count(),
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				var filteredCondimentItems = _halaal ? condiments.CondimentRefItems.Where(item => !item.Name.Contains(TSConstants.Bacon))
					.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty)
					: condiments.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty);

				foreach (var condimentItem in filteredCondimentItems)
				{
					if (condimentItem.Prices is not null)
					{
						category.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.00,
						});
					}

				}
				options.Add(category);

			}

			if (sides is not null && sides.Any())
			{
				var filteredSides = _halaal
					? sides.Where(side => !side.Name.Contains(TSConstants.Bacon))
					: sides;

				MrD.Menu.Option sideOption = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = $"Standard Sides {mealName}",
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.Next().ToString(),
					label = $"Choose a {GetMealSize(mealName).ToLower()} side"
				};
				var defaultPrice = sides.Any(x => x.IsDefault) ? sides.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.Price : (decimal)0.00;

				foreach (var side in filteredSides)
				{
					sideOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = side?.Name,
						sku = $"{side?.MenuItemId} : {side?.Prices.FirstOrDefault()?.Price}" ?? $"{_uniqueNumberGenerator.Next()} : {side?.Prices.FirstOrDefault()?.Price}",
						price = side.Prices.Any() ? (side.IsDefault ? 0.00F : (float)side.Prices?.FirstOrDefault()?.Price - (float)defaultPrice) : (float)0.00
					});
				}

				options.Add(sideOption);
			}

			if (drinks is not null && drinks.Any())
			{

				MrD.Menu.Option drinkOption = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = $"Standard Drinks {mealName}",
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.Next().ToString(),
					label = $"Choose a {GetMealSize(mealName).ToLower()} drink"
				};
				var filteredDrinks = drinks.Where(x => !TSConstants.ExcludedEspressoBeverages.Any(x.Name.Contains));
				var defaultPrice = filteredDrinks.Any(x => x.IsDefault) ? filteredDrinks.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.Price : (decimal)0.00;

				foreach (var drink in filteredDrinks.Where(x => _noShakes ? !x.DrinkTags.Any(y => y.Contains("Shakes")) : x.DrinkTags.Any()))
				{
					drinkOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = drink?.Name,
						sku = $"{drink?.MenuItemId} : {drink?.Prices.FirstOrDefault()?.Price}" ?? $"{_uniqueNumberGenerator.Next()} : {drink?.Prices.FirstOrDefault()?.Price}",
						price = drink.Prices.Any() && drink.IsDefault || ((float)drink.Prices?.FirstOrDefault()?.Price - (float)defaultPrice) < 0
						? 0.00F 
						: (float)drink.Prices?.FirstOrDefault()?.Price - (float)defaultPrice
					});
				}

				options.Add(drinkOption);
			}

			return options;
		}

		private string GetMealSize(string mealName)
		{
			return mealName.ToLower().Contains("medium") ? "medium" : "large";
		}

		private List<MrD.Menu.Option> MainItemKingBoxMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Option> options = new List<Option>();

			MrD.Menu.Option category = new MrD.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = mealName
			};
			var lowestDefaultMeal = FindLowestDefaultItem(comboMealItems) ?? "Default";
			var defaultPrice = comboMealItems.Any(x => x.Tags.Any(x => x.Contains(lowestDefaultMeal))) ? comboMealItems.Where(x => x.Tags.Any(x => x.Contains(lowestDefaultMeal))).FirstOrDefault()?.ComboPrices.FirstOrDefault()?.Price : (decimal)0.00;

			foreach (var item in comboMealItems)
			{

				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = $"{item?.MenuRefId.ToString()} : {item.ComboPrices?.FirstOrDefault()?.Price}",
					price = item.Tags is null || !item.Tags.Any(x => x.Contains(lowestDefaultMeal)) ? (float)item?.ComboPrices?.FirstOrDefault()?.Price - (float)defaultPrice : (float)0.00, //[TODO] : Stefan Come back to this
				});
			}
			options.Add(category);

			return options;
		}

		private List<MrD.Menu.Option> MainCondimentItemKingBoxMealOptions(CondimentsGroups condimentsGroups)
		{
			List<Option> options = new List<Option>();
			
			foreach (var condiments in condimentsGroups.Condiments)
			{
				MrD.Menu.Option category = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.CondimentRefItems.Count(),
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				var filteredCondimentItems = _halaal ? condiments.CondimentRefItems.Where(item => !item.Name.Contains(TSConstants.Bacon))
					.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty)
					: condiments.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty);

				foreach (var condimentItem in filteredCondimentItems)
				{
					if (condimentItem.Prices is not null)
					{
						category.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem?.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.01,
						});

					}
				}
				options.Add(category);
			}
			
			return options;
		}

		private List<OptionReference> KingValueAlacarteOptions(CondimentsGroups condimentsGroups, Action<MrD.Menu.Option> addOptionToMenu)
		{
			List<Option> options = new List<Option>();
			var optionList = new List<MrD.Menu.OptionReference>();
			foreach (var condiments in condimentsGroups.Condiments)
			{
				if (string.IsNullOrEmpty(condiments.Name))
				{
					continue;
				}
				MrD.Menu.Option category = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.CondimentRefItems.Count(),
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				foreach (var condimentItem in condiments.CondimentRefItems.
					OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty))
				{
					if (condimentItem.Prices is not null)
					{
						category.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem?.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.01,
						});

					}
				}
				options.Add(category);
			}

			options.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(options.Select(x => new MrD.Menu.OptionReference(x)));
			return optionList;
		}

		private List<MrD.Menu.Option> SideItemKidsMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Option> options = new List<Option>();

			MrD.Menu.Option category = new MrD.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = $"Choose Your {mealName}"
			};

			var filteredComboMealItems = _noShakes
				? comboMealItems.Where(x => !x.MenuItemName.Contains(TSConstants.Shakes))
				: comboMealItems;

			var defaultPrice = filteredComboMealItems.Any(x => x.Tags is not null && x.Tags.Any(x => x.Contains("Default"))) ? filteredComboMealItems.Where(x => x.Tags.Any(x => x.Contains("Default"))).FirstOrDefault()?.ComboPrices.FirstOrDefault()?.Price : (decimal)0.00;

			foreach (var item in filteredComboMealItems)
			{
				var price = (float)item?.ComboPrices?.FirstOrDefault()?.Price - (float)defaultPrice;
				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = $"{item?.MenuRefId} : {item?.ComboPrices.FirstOrDefault()?.Price}",
					price = price < 0
					? 0
					: item.Tags is null || !item.Tags.Any(x => x.Contains("Default"))
					? price
					: (float)0.00
				});
			}
			options.Add(category);

			return options;
		}
		private List<MrD.Menu.Option> MainItemKidsMealOptions(CondimentsGroups condimentsGroups,string mealName)
		{
			List<Option> options = new List<Option>();

			foreach (var condiments in condimentsGroups.Condiments)
			{
		
				MrD.Menu.Option category = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.MaximumCount == 0 
					? condiments.CondimentRefItems.Count() 
					: condiments.MaximumCount,
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				var filteredCondimentItems = _halaal ? condiments.CondimentRefItems.Where(item => !item.Name.Contains(TSConstants.Bacon))
					.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty)
					: condiments.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty);

				foreach (var condimentItem in filteredCondimentItems)
				{
					if (condimentItem.Prices is not null)
					{
						category.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem?.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.00,
						});
					}

				}
				options.Add(category);

			}
			return options;
		}

		private List<MrD.Menu.Option> MainItemFamilyMealOptions(ComboGroups comboGroups, string mealName, ref bool mainItemCheckComplete, ref int mainItemCount)
		{
			List<Option> options = new List<Option>();

			MrD.Menu.Option category = new MrD.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = mealName
			};

			var lowestDefaultMeal = FindLowestDefaultItem(comboGroups.ComboMealItems);
			var defaultPrice = comboGroups.ComboMealItems.Any(x => lowestDefaultMeal is not null && x.Tags.Any(x => x.Contains(lowestDefaultMeal))) ? comboGroups.ComboMealItems.Where(x => x.Tags.Any(x => x.Contains(lowestDefaultMeal))).FirstOrDefault()?.ComboPrices.FirstOrDefault()?.Price : (decimal)0.00;
			defaultPrice = lowestDefaultMeal is null ? comboGroups.ComboMealItems.FirstOrDefault().ComboPrices.FirstOrDefault().Price : defaultPrice;

			var filteredComboMealItems = _halaal
				? comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon))
				: comboGroups.ComboMealItems;

			foreach (var item in filteredComboMealItems)
			{

				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = IsMainItem(ref mainItemCheckComplete, ref mainItemCount, comboGroups)
					? $"{item?.MenuRefId}{Constants.MainItemIdentifier} : {item?.ComboPrices.FirstOrDefault()?.Price}"
					: $"{item?.MenuRefId.ToString()} : {item?.ComboPrices.FirstOrDefault()?.Price}" ,
					price = (float)item.ComboPrices.FirstOrDefault().Price - (float)defaultPrice,
				});
			}
			options.Add(category);

			return options;
		}

		private List<AddOnReference> CreateStandardMealAddon(List<Sides> sideAddons, Action<Addon> addOptionToMenu, string variantName)
		{
			var addOnList = new List<AddOnReference>();

			var itemAddOns = StandardMealSideAddOns(sideAddons, variantName) ?? new List<Addon>();
			itemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(itemAddOns.Select(x => new MrD.Menu.AddOnReference(x)));
			
			return addOnList;
		}

		private List<AddOnReference> CreateKingBoxAddons(ComboGroups sideGroup, Action<Addon> addOptionToMenu)
		{
			var addOnList = new List<AddOnReference>();
			var mainItemCheckComplete = false;
			var mainItemCount = 0;

			var itemAddOns = MainItemFamilyMealAddOns(sideGroup, ref mainItemCheckComplete, ref mainItemCount) ?? new List<Addon>();
			itemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(itemAddOns.Select(x => new MrD.Menu.AddOnReference(x)));

			return addOnList;
		}

		private List<AddOnReference> CreateKingJuniorAddons(ComboGroups sideGroup, Action<Addon> addOptionToMenu)
		{
			var addOnList = new List<AddOnReference>();
			var mainItemCheckComplete = false;
			var mainItemCount = 0;

			var itemAddOns = SideItemKingJuniorAddOns(sideGroup) ?? new List<Addon>();
			itemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(itemAddOns.Select(x => new MrD.Menu.AddOnReference(x)));

			return addOnList;
		}

		private List<AddOnReference> CreateFamilyMealAddOn(List<ComboGroups> comboGroups, Action<Addon> addOptionToMenu)
		{
			var addOnList = new List<AddOnReference>();
			var mainItemCheckComplete = false;
			var mainItemCount = 0;

			foreach (var item in comboGroups)
			{
				var mainItemAddOns = comboGroups != null ? MainItemFamilyMealAddOns(item, ref mainItemCheckComplete, ref mainItemCount) : new List<Addon>();
				mainItemAddOns.ForEach(option => addOptionToMenu(option));
				addOnList.AddRange(mainItemAddOns.Select(x => new MrD.Menu.AddOnReference(x)));
			}
			return addOnList;

		}

		private List<MrD.Menu.Addon> StandardMealSideAddOns(List<Sides> sides, string variantName)
		{
			List<Addon> options = new List<Addon>();

			MrD.Menu.Addon addonGroup = new MrD.Menu.Addon()
			{
				id = _uniqueNumberGenerator.Next(),
				name = $"{variantName.Replace("Meal", "").Trim()} Sides",
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = "Choose Your Side",
				price_modifier = "SUM_PRICES"
			};

			var filteredSides = _halaal ? sides.Where(side => !side.Name.Contains(TSConstants.Bacon))
				: sides;

			foreach (var side in filteredSides)
			{
				var defaultPrice = filteredSides?.FirstOrDefault(x => x.IsDefault)?.Prices?.FirstOrDefault()?.Price;
				addonGroup.items.Add(new AddonItem()
				{
					id = _uniqueNumberGenerator.Next(),
					variant_id = 0,
					sku = $"{side.MenuItemId} : {side.Prices?.FirstOrDefault()?.Price}",
					send_down_extras = true,
					send_down_options = true,
					price = (float)(side.Prices.FirstOrDefault().Price - defaultPrice)
				});
			}
			
			options.Add(addonGroup);

			return options;
		}

		private List<MrD.Menu.Addon> MainItemFamilyMealAddOns(ComboGroups comboGroups,
			ref bool mainItemCheckComplete, ref int mainItemCount)
		{
			List<Addon> options = new List<Addon>();

			MrD.Menu.Addon category = new MrD.Menu.Addon()
			{
				id = _uniqueNumberGenerator.Next(),
				name = comboGroups.Name,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = comboGroups.Name.Contains("Nuggets") 
				? "Nuggets" 
				: comboGroups.Name.Contains(TSConstants.FriesSmall)
				? $"Choose your Fries"
				: $"Choose your {comboGroups.Name}",
				price_modifier = "SUM_PRICES"
			};

			var filteredCmbItems = _halaal ? comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon))
				: comboGroups.ComboMealItems;

			foreach (var item in filteredCmbItems)
			{
				if (item.ComboPrices is not null)
				{
					var defaultPrice = filteredCmbItems.FirstOrDefault(x => x.IsDefault).ComboPrices?.FirstOrDefault()?.Price;
					category.items.Add(new AddonItem()
					{
						id = _uniqueNumberGenerator.Next(),
						variant_id = 0,
						sku = IsMainItem(ref mainItemCheckComplete, ref mainItemCount, comboGroups) && 
						(!comboGroups.Name.Contains(TSConstants.Fries) || !comboGroups.Name.Contains(TSConstants.Sides))
						? $"{item.MenuRefId}{Constants.MainItemIdentifier} : {item.ComboPrices?.FirstOrDefault()?.Price}"
						: $"{item.MenuRefId} : {item.ComboPrices?.FirstOrDefault()?.Price}",
						send_down_extras = true,
						send_down_options = true,
						price = comboGroups.Name.Contains(TSConstants.Sides) || comboGroups.Name.Contains(TSConstants.Fries)
						? (float)(item.ComboPrices.FirstOrDefault()?.Price - defaultPrice)
						: 0.00F

					});
				}
			}
			options.Add(category);

			return options;
		}

		private List<MrD.Menu.Addon> SideItemKingJuniorAddOns(ComboGroups comboGroups)
		{
			List<Addon> options = new List<Addon>();

			MrD.Menu.Addon category = new MrD.Menu.Addon()
			{
				id = _uniqueNumberGenerator.Next(),
				name = comboGroups.ComboMealItems?.FirstOrDefault()?.MenuItemName,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = "Choose Your Fries",
				price_modifier = "SUM_PRICES",
			};

			var filteredCmbItems = _halaal ? comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon))
				: comboGroups.ComboMealItems;

			foreach (var item in filteredCmbItems)
			{
				if (item.ComboPrices is not null)
				{
					var defaultPrice = filteredCmbItems.FirstOrDefault(x => x.IsDefault).ComboPrices?.FirstOrDefault()?.Price;
					category.items.Add(new AddonItem()
					{
						id = _uniqueNumberGenerator.Next(),
						variant_id = 0,
						sku = $"{item.MenuRefId} : {item.ComboPrices?.FirstOrDefault()?.Price}",
						send_down_extras = true,
						send_down_options = true,
						price = (float)(item.ComboPrices.FirstOrDefault()?.Price - defaultPrice)
					});
				}
			}
			options.Add(category);

			return options;
		}

		private bool IsMainItem(ref bool mainItemCheckComplete, ref int mainItemCount, ComboGroups comboGroups)
		{
			if (mainItemCheckComplete)
				return false;

			if (comboGroups.IsMainGroup)
			{
				mainItemCount++;

				if (mainItemCount == comboGroups.ComboMealItems.Count())
				{
					mainItemCheckComplete = true;
				}
				return true;
			}

			return false;
		}


		public double MainItemPricing(Meal meal)
		{
			var burger = (double)meal.ALaCarte.Prices?.FirstOrDefault()?.Price;
			var side = meal.Sides?.FirstOrDefault(x => x.IsDefault) is not null && (bool)meal.Sides?.FirstOrDefault(x => x.IsDefault)?.Prices.Any() ? (double)meal.Sides?.FirstOrDefault(x => x.IsDefault)?.Prices?.FirstOrDefault()?.Price : (double)0.00;
			var drink = meal.Drinks?.FirstOrDefault(x => x.IsDefault) is not null && (bool)meal.Drinks?.FirstOrDefault(x => x.IsDefault)?.Prices.Any() ? (double)meal.Drinks?.FirstOrDefault(x => x.IsDefault)?.Prices?.FirstOrDefault()?.Price : (double)0.00;


			return burger + side + drink;
		}

		public double AltenrativeMainItemPricing(List<ComboGroups> meal)
		{
			var total = (decimal)0.00;
			try
			{
				meal.ForEach(x =>
				{
					if (x.IsMainItem)
					{
						total += (decimal)x.ComboMealItems.FirstOrDefault().ComboPrices?.FirstOrDefault()?.Price;
					}
					else
					{
						total += (decimal)x.ComboMealItems.Where(x => x?.Tags is not null
							&& x.Tags.Any(x => x.Contains("Default")))
						.Select(x => x.ComboPrices?.FirstOrDefault()).FirstOrDefault()?.Price;
					}
				});
			}
			catch(Exception ex)
			{

			}

			return (double)total;
		}

		public decimal KingValueAlacartePricing(ComboMealItems item)
		{
			return (decimal)item.AlaCarteItemPrices?.FirstOrDefault()?.Price;
		}

		public double MainFamilyMealItemPricing(List<ComboGroups> meal)
		{
			var totalFamilyMeal = 0.00;

			meal.Select(x =>
			{
				totalFamilyMeal += (double)x.ComboMealItems.FirstOrDefault().ComboPrices.FirstOrDefault().Price;
				return totalFamilyMeal;
			}).ToList();


			return totalFamilyMeal;
		}

		public double MainAddOnItemPricing(ComboMealItems meal)
		{
			var total = meal.ComboPrices.Select(x => x.Price).Sum();

			return (double)total;
		}

		public static string? FindLowestDefaultItem(IEnumerable<ComboMealItems> comboMealItems)
		{
			Regex regex = new Regex(@"Default \d+");

			return comboMealItems
		   .Where(item => item != null && item.Tags != null)
		   .SelectMany(item => item.Tags.Where(tag => tag != null))
		   .Select(tag => new
		   {
			   Tag = tag,
			   Match = regex.Match(tag),
			   Success = regex.Match(tag).Success
		   })
		   .Where(x => x.Match.Success)
		   .OrderBy(x => x.Match.Value)
		   .Select(x => x.Tag)
		   .FirstOrDefault();
		}

	}
}
