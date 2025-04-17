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
using Persistence;
using PoS;
using PoS.TransactionServices;
using PoS.TransactionServices.DTO;
using TransactionServices;
using Utilities.Models;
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
		private readonly TSSignInService _signInService;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private bool _ignoreShakes = false;
		private bool _halaal;

		private MrDMenu _mrdMenu = new MrDMenu();


		public TransactionServicesMrDMenuGenerator(ILogger<TransactionServicesMrDMenuGenerator> logger, TransactionService transactionService, MrDRSSPService mrdService, IOptions<MenuGenerationSettings> menuGenerationSettings, 
			ITokenService tokenService, IBlobClientService blobClientService, TSSignInService signInService, ITSAuthenticationService tsAuthenticationService) : base(logger, transactionService)
		{
			_mrdService = mrdService;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
			_tokenService = tokenService;
			_blobService = blobClientService;
			_signInService = signInService;
			_tsAuthenticationService = tsAuthenticationService;
		}

		public async Task MenuGenerator()
		{
			var menuResponseList = new List<MenuResponseModel>();
			var cachedMenus = new ConcurrentDictionary<string, TSMenu>();
			var tasks = new List<Task>();

			foreach(var detail in _menuGenerationSettings.MrD.TSMenuDetail)
			{
				tasks.Add(ProcessMenuDetail(cachedMenus, detail, menuResponseList));
			}

			await Task.WhenAll(tasks);

			_logger.LogInformation(JsonConvert.SerializeObject(menuResponseList));
			
		}

		public async Task ProcessMenuDetail(ConcurrentDictionary<string, TSMenu> cachedMenus, TSMenuDetail detail, List<MenuResponseModel> menuResponseList)
		{
			if (!cachedMenus.ContainsKey(detail.StoreId))
			{
				var tsMenu = await GetTransactionServicesMenu(detail.StoreId, TSConstants.MrDRevenueCentre);
				if (tsMenu.IsFailure)
				{
					_logger.LogError($"Failed to retrieve menu for store {detail.StoreId}: {tsMenu.Error}");
					return;
				}

				cachedMenus.TryAdd(detail.StoreId, tsMenu.Value);
			}

			_ignoreShakes = detail.MenuType.Contains("NoShakes");
			_halaal = detail.MenuType.ToLower().Contains("halaal");
			_mrdMenu = new MrDMenu();

			var menu = PopulateMrDMenu(cachedMenus[detail.StoreId], detail.MenuType);
			await UploadMenu(menu, menuResponseList);
		}

		private async Task<List<MenuResponseModel>> UploadMenu(MrDMenu menu, List<MenuResponseModel> menuResponseList)
		{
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
				_logger.LogInformation($"MrD Menu type: {menu.menu_type} id:{menuResult.Value} NoShakes:{_ignoreShakes} uploaded");
			}
			var jsonMenuResponse = JsonConvert.SerializeObject(menuResponseList);
			return menuResponseList;
		}

		private MrDMenu PopulateMrDMenu(TSMenu tsMenu, string menuType)
		{

			_mrdMenu.name = $"{MenuName} - {menuType}";
			_mrdMenu.menu_type = menuType;
			var featuredItems = new Dictionary<int, string>();

			foreach (var section in tsMenu.Sections.OrderBy(x => x.Title).Where(x => !TSConstants.ExcludedSections.Any(y => x.Title.Contains(y))))
			{
				var menuSection = new Section() { name = section.StrippedTitle, sku = _uniqueNumberGenerator.Next().ToString() };
				
				switch (section.StrippedTitle.DehumanizeTo<MenuSections>())
				{
					case MenuSections.Whoppers:
					case MenuSections.BeefBurgers: 
					case MenuSections.ChickenBurgers:
					case MenuSections.SidesAndDips:
					case MenuSections.NewOnTheMenu:
					case MenuSections.Favourites:
						ComboMealGeneration(tsMenu, section, menuSection, featuredItems); 
						break;
					case MenuSections.FamilyMeals: 
						FamilyMealGeneration(tsMenu, section, menuSection, featuredItems); 
						break;
					case MenuSections.KingsChicken:
					case MenuSections.KingValueMeals:
						KingBoxMealGeneration(tsMenu, section, menuSection, featuredItems); 
						break;
					case MenuSections.KidsJuniorMeals:
						KidsMealGeneration(tsMenu, section, menuSection, featuredItems); 
						break;
					case MenuSections.Beverages: 
						BeveragesGeneration(tsMenu, section, menuSection, featuredItems); 
						break;
					default: break;
				};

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

		private void BeveragesGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems)
		{
			PopulateColdBeverages(tsMenu, menuSection, featuredItems);

			PopulateEspressoBeverages(tsMenu, featuredItems);

			PopulateShakes(tsMenu, featuredItems);
		}

		private void PopulateShakes(TSMenu tsMenu, Dictionary<int, string> featuredItems)
		{
			if (!_ignoreShakes)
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
							_default = x.Name.Contains("Small") ? true : false,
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
							_default = x.Name.Contains("Short") ? true : false,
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
							_default = x.Name.Contains("Small") ? true : false,
						}).ToList()
					});
				}

				AddMenuSection(menuSection);
			}
		}

		private void KidsMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems)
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
				foreach (var meal in groupedKidsJuniorMeals.Where(x => x.Key is not null))
				{
					var kidMealsFlattened = meal.SelectMany(x => x).ToList();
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
							$": {x.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.ComboPrices.FirstOrDefault()?.Price}",
							options = CreateKidsMealOption(kidMealsFlattened, (m) => _mrdMenu.options.Add(m))
						}).ToList()
					});
				}

				AddMenuSection(menuSection);

			}
		}

		private void KingBoxMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems)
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
				foreach (var meal in groupedKingBoxComboMeals.Where(x => x.Key is not null))
				{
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
							options = CreateKingBoxMealOption(x, (m) => _mrdMenu.options.Add(m))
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
				}
				if (menuSection.name != "Chicken Burgers" && menuSection.name != "Family Meals")
				{
					AddMenuSection(menuSection);
				}

			}
		}

		private void ComboMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems)
		{
			DefaultComboMeals(tsMenu, section, menuSection, featuredItems);
			KingBoxMealGeneration(tsMenu, section, menuSection, featuredItems);
		}

		private void DefaultComboMeals(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection, Dictionary<int, string> featuredItems)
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
			

			foreach (var meal in groupedComboMeals.Where(x => x.Key is not null))
			{
				var id = _uniqueNumberGenerator.Next();
				FeaturedItemCheck(meal.Key, id, featuredItems);

				menuSection.items.Add(new Item
				{
					name = meal.Key.Replace("Meal", ""),
					id = id,
					sku = _uniqueNumberGenerator.Next().ToString(),
					image_url = meal.LastOrDefault()?.ALaCarte.ImageUrl,
					visible = true,
					description = meal.FirstOrDefault()?.ALaCarte.Description,
					variants = meal.Select(x => new MrD.Menu.Variant
					{
						name = x.Name == x.ALaCarte.Name ? x.ALaCarte.Name : $"{x.ALaCarte.Name} {x.Name}",
						id = _uniqueNumberGenerator.Next(),
						price = (float)MainItemPricing(x),
						sku = string.IsNullOrEmpty(x.Id) ? $"{x.ALaCarte.MenuItemId} : {x.ALaCarte.Prices.FirstOrDefault()?.Price}"
						: $"{x.Id} - {x.ALaCarte.MenuItemId} : {x.ALaCarte.Prices.FirstOrDefault()?.Price}",
						_default = x.Name == TSConstants.Only ? true : false,
						options = CreateVarientOption(x, (m) => _mrdMenu.options.Add(m))
					}).ToList()
				});
			}

			AddMenuSection(menuSection);

		}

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
				var addOnSection = CreateAddOnSection();
				
				foreach (var familyMeal in groupedFamilyComboMeals.Where(x => x.Key is not null))
				{
					//Family Meals Logic
					
					var familyMealFlattened = familyMeal.SelectMany(x => x);
					var options = familyMealFlattened.Where(x => x.Name.Contains("Fries") || x.Name.Contains("Sides") || x.Name.Contains("Drink")).ToList();
					var addOns = familyMealFlattened.Except(options).ToList();

					var variantIdDictionary = new Dictionary<string, int>();
					var itemId = _uniqueNumberGenerator.Next();
					FeaturedItemCheck(familyMeal.Key, itemId, featuredItems);

					menuSection.items.Add(new Item
					{
						name = familyMeal.Key,
						id = itemId,
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = familyMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						description = familyMeal.FirstOrDefault()?.FirstOrDefault()?.Description,
						visible = true,
						variants = familyMeal.Select(x => new MrD.Menu.Variant
						{
							name = familyMeal.Key,
							id = _uniqueNumberGenerator.Next(),
							price = (float)MainFamilyMealItemPricing(x),
							sku = x.FirstOrDefault()?.ComboMealId,
							options = CreateFamilyMealOption(options, (m) => _mrdMenu.options.Add(m)),
							addons = CreateFamilyMealAddOn(addOns, (m) => _mrdMenu.addons.Add(m)),
							visible = true
						}).ToList()
					});

					foreach (var meal in addOns)
					{
						addOnSection.items.Add(new Item
						{
							name = meal.Name,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							visible = true,
							variants = meal.ComboMealItems.Select(x =>
							{
								var variantID = _uniqueNumberGenerator.Next();
								variantIdDictionary.TryAdd(x.MenuRefId, variantID);
								
								return new MrD.Menu.Variant
								{
									name = x.MenuItemName,
									id = variantID,
									price = (int)Math.Truncate(MainAddOnItemPricing(x)),
									sku = x?.MenuRefId.ToString(),
									options = CreateAddOnVarientOption(x, (m) => _mrdMenu.options.Add(m)),
									visible = true

								};
							}
							).ToList()

						});
					}

					_mrdMenu.addons.ForEach(x =>
					{
						x.items.ForEach(item =>
						{
							variantIdDictionary.TryGetValue(item.sku.Split("--")[0].Split(":")[0].Trim(), out var newValue);
							if(newValue != 0)
							{
								item.variant_id = newValue;
							}
							
						});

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

		private void AddMenuSection(Section menuSection)
		{
			if (menuSection.items.Any())
			{
				_mrdMenu.sections.Add(menuSection);
				_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
			}
		}

		private Section CreateAddOnSection()
		{
			return new Section
			{
				id = _uniqueNumberGenerator.Next(),
				sku = "No Sku",
				items = new List<Item>(),
				name = $"AddOns For King Size Combo",
				availability = new Availability
				{
					status = "hidden"
				}
			};
		}

		private List<MrD.Menu.OptionReference> CreateVarientOption(Meal meal, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			var mainItemOptions = meal.ALaCarte != null ? MainItemOptions(meal.ALaCarte.CondimentGroups, meal.Sides, meal.Drinks, meal.Name) : new List<Option>();
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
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
			foreach (var item in comboGroups)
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
			foreach (var item in comboGroups)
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


		private List<MrD.Menu.Option> MainItemOptions(CondimentsGroups condimentsGroups, List<Sides>? sides, List<Drinks>? drinks, string mealName, bool isFamilyMeal = false)
		{
			List<Option> options = new List<Option>();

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
					maximum_select = condiments.MaximumCount,
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				foreach (var condimentItem in condiments.CondimentRefItems)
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
						_default = side.IsDefault,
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

				foreach (var drink in filteredDrinks.Where(x => _ignoreShakes ? !x.DrinkTags.Any(y => y.ToLower().Contains("shake")) : x.DrinkTags.Any()))
				{
					drinkOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = drink?.Name,
						sku = $"{drink?.MenuItemId} : {drink?.Prices.FirstOrDefault()?.Price}" ?? $"{_uniqueNumberGenerator.Next()} : {drink?.Prices.FirstOrDefault()?.Price}",
						_default = drink.IsDefault,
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
				if (string.IsNullOrEmpty(condiments.Name))
				{
					continue;
				}
				MrD.Menu.Option category = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.MaximumCount,
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				foreach (var condimentItem in condiments.CondimentRefItems)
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
					maximum_select = condiments.MaximumCount,
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				foreach (var condimentItem in condiments.CondimentRefItems)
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
				label = (mealName.ToLower().Contains("side") || mealName.ToLower().Contains("fries")) ? "Choose a side" : "Choose a drink"
			};

			var filteredComboMealItems = _ignoreShakes
				? comboMealItems.Where(x => !x.MenuItemName.ToLower().Contains(TSConstants.Shakes))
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
					_default = item.Tags is not null ? item.Tags.Any(x => x.Contains("Default")) : false,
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
				if (string.IsNullOrEmpty(condiments.Name))
				{
					continue;
				}
				MrD.Menu.Option category = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.MaximumCount,
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				foreach (var condimentItem in condiments.CondimentRefItems)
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
				label = mealName.ToLower().Contains("fries") ? $"Choose a fries size" : mealName.ToLower().Contains("sides") ? "Choose a side" : "Choose a 2L drink"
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
					_default = item?.Tags is not null ? item.Tags.Any(x => x.Contains(lowestDefaultMeal)) : false,
					price = (float)item.ComboPrices.FirstOrDefault().Price - (float)defaultPrice,
				});
			}
			options.Add(category);

			return options;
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
				label = comboGroups.Name.Contains("Nuggets") ? "Nuggets" : $"Choose your - {comboGroups.Name}",
				price_modifier = "0"
			};

			foreach (var item in comboGroups.ComboMealItems)
			{
				if (item.ComboPrices is not null)
				{
					category.items.Add(new AddonItem()
					{
						id = _uniqueNumberGenerator.Next(),
						variant_id = 0,
						sku = IsMainItem(ref mainItemCheckComplete, ref mainItemCount, comboGroups)
						? $"{item.MenuRefId}{Constants.MainItemIdentifier} : {item.ComboPrices?.FirstOrDefault()?.Price}"
						: $"{item.MenuRefId} : {item.ComboPrices?.FirstOrDefault()?.Price}",
						send_down_extras = true,
						send_down_options = true,
						price = 0.00F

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
