using Common;
using CSharpFunctionalExtensions;
using Kiosk.Menu;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MrD;
using MrD.Menu;
using Newtonsoft.Json;
using Persistence;
using PoS;
using PoS.TransactionServices.DTO;
using TransactionServices;
using Utilities.Models;
using static Azure.Core.HttpHeader;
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
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly TransactionService _service;
		private readonly Repository _repository;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		public string MenuName = $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()}";
		private int menuItemId = 1;
		private List<string> _excludedSections = new List<string>
		{
			"Promotions",
			"Desserts",
			"Hot Beverages",
			"Espresso Beverages"
		};

		private List<string> _includeSections = new List<string>
		{
			"Whoppers",
			"Family Meals",

		};
		public TransactionServicesMrDMenuGenerator(ILogger<TransactionServicesMrDMenuGenerator> logger, OHEICSService service, TransactionService transactionService, MrDRSSPService mrdService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings, Repository repository) : base(logger, transactionService, menuGenerationSettings)
		{
			_mrdService = mrdService;
			_blobStorageClient = blobStorageClient;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
			_repository = repository;
		}

		public async Task MenuGenerator()
		{
			var signIn = new SignInHostedService(_service);
			await signIn.StartAsync(CancellationToken.None);

			var menuResponseList = new List<MenuResponseModel>();

			var menuTypeGenerations = _menuGenerationSettings.MrD.MenuDetail
				.Select(async menuType =>
				{
					var tsMenu = await GetTransactionServicesMenu(); // Map StoreId in config to Store Idin MenuSumarry call
					var menu = PopulateMrDMenu(tsMenu.Value);
					//var result = await UploadMenu(menu, menuResponseList);
				});

			foreach (var task in menuTypeGenerations)
			{
				await task.ConfigureAwait(false);
			}
		}

		private async Task<(Result, List<MenuResponseModel>)> UploadMenu(MrDMenu menu, List<MenuResponseModel> menuResponseList)
		{
			var menuResult = await _mrdService.UploadMenu(menu).ConfigureAwait(false);
			if (!menuResult.IsSuccess)
			{
				_logger.LogError(menuResult.Error);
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
				_logger.LogInformation($"MrD Menu type: {menu.menu_type} id:{menuResult.Value} uploaded");
			}
			return (menuResult, menuResponseList);
		}

		private MrDMenu PopulateMrDMenu(TSMenu tsMenu, string menuType = "test")
		{
			menuItemId = 1;
			var mrdMenu = new MrDMenu
			{
				name = $"{MenuName} - {menuType}",
				menu_type = menuType
			};

			foreach (var section in tsMenu.Section.Where(x => _includeSections.Any(y => x.Title.Contains(y))))
			{
				var menuSection = new Section() { name = section.Title, sku = _uniqueNumberGenerator.Next().ToString() };


				var groupedComboMeals = tsMenu.ComboMeals
						.Where(x => x != null && section.ItemNames.Contains(x?.Name) && x?.Name != "Family Meal" && !x.FamilyCombos.Any()) //[TODO: Stefan remove magic strings]
						.SelectMany(x => new[] { x.ALaCarte, x.MediumMeal, x.LargeMeal },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x?.Name,
							x => x.Meal
						);

				var groupedFamilyComboMeals = tsMenu.ComboMeals
						.Where(x => section.ItemNames.Select(x => x?.ToLower()).Contains(x.Name?.ToLower()) && x.FamilyCombos.Any())
						.SelectMany(x => new[] { x.FamilyCombos },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);

				foreach (var meal in groupedComboMeals)
				{
					menuSection.items.Add(new Item
					{
						name = meal.Key,
						id = _uniqueNumberGenerator.Next(),
						sku = _uniqueNumberGenerator.Next().ToString(),
						variants = meal.Select(x => new MrD.Menu.Variant
						{
							name = $"{meal.Key} {x.Name}",
							id = _uniqueNumberGenerator.Next(),
							price = (x.ALaCarte != null && x.ALaCarte.Prices.Any()) ? (float)x.ALaCarte?.Prices?.FirstOrDefault().Price : (float)0.01,//[TODO]:  Setup Pricing logic
							sku = x.ALaCarte?.MenuItemId, //[TODO]: Need to look into this ID
															 //Options: Modiefier Groups
							options = CreateVarientOption(x, (m) => mrdMenu.options.Add(m))
						}).ToList()
					});
				}

				if (menuSection.items.Any())
				{
					mrdMenu.sections.Add(menuSection);
					mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}

				if (groupedFamilyComboMeals.Any())
				{
					//Family Meals Logic
					var addOnSection = CreateAddOnSection();

					foreach (var familyMeal in groupedFamilyComboMeals)
					{
						var familyMealFlattened = familyMeal.SelectMany(x => x);
						var test = familyMealFlattened.Where(x => x.Name.Contains("Fries") || x.Name.Contains("Drink")).ToList();
						var test2 = familyMealFlattened.Except(test).ToList();

						var testDictionary = new Dictionary<string, int>();

						menuSection.items.Add(new Item
						{
							name = familyMeal.Key,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							variants = familyMeal.Select(x => new MrD.Menu.Variant
							{
								name = familyMeal.Key,
								id = _uniqueNumberGenerator.Next(),
								price = (float)0.01, // [TODO:] Stefan Family Meal Price Calc
								sku = "Needs to be passed in", // [TODO:] Stefan Map correctly
								options = CreateFamilyMealOption(test, (m) => mrdMenu.options.Add(m)),//
								addons = CreateFamilyMealAddOn(test2, (m) => mrdMenu.addons.Add(m))
							}).ToList()
						});

						foreach (var meal in familyMealFlattened)
						{
							var variantID = _uniqueNumberGenerator.Next();

							
							addOnSection.items.Add(new Item
							{
								name = meal.Name,
								id = _uniqueNumberGenerator.Next(),
								sku = _uniqueNumberGenerator.Next().ToString(),
								variants = meal.ComboMealItems.Select(x => 
								{
									testDictionary.TryAdd(x.MenuRefId, variantID);
									return new MrD.Menu.Variant
									{
										name = meal.Name,
										id = variantID,
										price = (x != null && x.Prices.Any()) ? (float)x?.Prices?.FirstOrDefault().Price : (float)0.01,//[TODO]:  Setup Pricing logic
										sku = x?.MenuRefId.ToString(), //[TODO]: Need to look into this ID
																	   //Options: Modiefier Groups
										options = CreateAddOnVarientOption(x, (m) => mrdMenu.options.Add(m)),

									};
								}
								).ToList()

							});
						}

						mrdMenu.addons.ForEach(x =>
						{
							//x.items.ForEach(x => { testDictionary.TryGetValue(x., out var newValue) ? item.variant_id = newValue : 0 });
							x.items.Select(item => testDictionary.TryGetValue(x.sku, out var newValue) ? item.variant_id = newValue : 0);
							
						});
					}

					if (menuSection.items.Any())
					{
						mrdMenu.sections.Add(menuSection);
						mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
					}

					if (addOnSection.items.Any())
					{
						mrdMenu.sections.Add(addOnSection);
						mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
					}

					//mrdMenu.sections.Add(PopulateItemForAddOn(addOnSection, mrdMenu, groupedFamilyComboMeals));
				}


			}



			var jsonObject = JsonConvert.SerializeObject(mrdMenu);
			var filePath = @"C:\Users\stefan\Desktop\MenuGeneratorOutput\output.txt";
			System.IO.File.WriteAllText(filePath, jsonObject);

			foreach (var option in mrdMenu.options)
			{
				if (!option.items.Any())
				{
					Console.WriteLine($"Option: {option} item is empty");
				}
			}
			Console.WriteLine(jsonObject);
			return mrdMenu;
		}


		private Section CreateAddOnSection()
		{
			return new Section
			{
				id = _uniqueNumberGenerator.Next(),
				sku = "No Sku",
				items = new List<Item>(),
				name = "AddOns For King Size Combo",
				availability = new Availability
				{
					status = "hidden"
				}
			};
		}

		private Item PopulateMainItemsForAddOns(Item meal, ILookup<string, List<ComboGroups>> familyComboGroup)
		{
			var mainItemsDisplayOrder = meal.variants.FirstOrDefault().options.Count > 5 ? new List<int> { 0, 1, 2, 3 } : new List<int> { 0, 1, 2, 3, 4 };
			var meals = familyComboGroup.Where(x => x.Key == meal.name).FirstOrDefault();
			//var relatedProducts = meals.Select(x => x.RelatedProducts).FirstOrDefault();

			return meal;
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
			foreach (var item in comboGroups)
			{
				var mainItemOptions = comboGroups != null ? MainItemFamilyMealOptions(item.ComboMealItems, item.Name) : new List<Option>();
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
				if (string.IsNullOrEmpty(condiments.CondimentGroupRefName))
				{
					continue;
				}
				MrD.Menu.Option category = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.CondimentGroupRefName,
					maximum_select = 1, // [TODO] : Flesh out logic
					minimum_select = 0,  // [TODO] : Flesh out logic
					sku = condiments.CondimentGroupRefId.ToString(), //[TODO] : Fleshout SKU name for Family Meal
					label = "Test"
				};

				foreach (var condimentItem in condiments.CondimentRefItems)
				{

					category.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = condimentItem?.Name,
						sku = condimentItem?.Id,
						//_default = option.IsDefault,
						price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.01,
					});

				}
				options.Add(category);

			}
			if (sides is not null && sides.Any())
			{

				MrD.Menu.Option sideOption = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = $"Standard Sides {mealName}",
					maximum_select = 1, // [TODO] : Flesh out logic
					minimum_select = 0,  // [TODO] : Flesh out logic
					sku = _uniqueNumberGenerator.Next().ToString(), //[TODO] : Fleshout SKU name for Family Meal
					label = "Test"
				};

				foreach (var side in sides)
				{
					sideOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = side?.Name,
						sku = side?.Id ?? _uniqueNumberGenerator.Next().ToString(),
						//_default = option.IsDefault,
						//price = (float)option.Price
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
					maximum_select = 1, // [TODO] : Flesh out logic
					minimum_select = 0,  // [TODO] : Flesh out logic
					sku = _uniqueNumberGenerator.Next().ToString(), //[TODO] : Fleshout SKU name for Family Meal
					label = "Test"
				};

				foreach (var drink in drinks)
				{
					drinkOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = drink?.Name,
						sku = drink?.Id ?? _uniqueNumberGenerator.Next().ToString(),
						//_default = option.IsDefault,
						//price = (float)option.Price
					});
				}

				options.Add(drinkOption);
			}

			return options;
		}


		private List<MrD.Menu.Option> MainItemFamilyMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Option> options = new List<Option>();

			MrD.Menu.Option category = new MrD.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1, // [TODO] : Flesh out logic
				minimum_select = 0,  // [TODO] : Flesh out logic
				sku = _uniqueNumberGenerator.Next().ToString(), //[TODO] : Fleshout SKU name for Family Meal
				label = "Test"
			};

			foreach (var item in comboMealItems)
			{

				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = item?.MenuRefId.ToString(),
					//_default = option.IsDefault,
					//price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.01,
				});
			}
			options.Add(category);

			return options;
		}

		private List<AddOnReference> CreateFamilyMealAddOn(List<ComboGroups> comboGroups, Action<Addon> addOptionToMenu)
		{
			var addOnList = new List<AddOnReference>();
			foreach (var item in comboGroups)
			{
				var mainItemAddOns = comboGroups != null ? MainItemFamilyMealAddOns(item.ComboMealItems, item.Name) : new List<Addon>();
				mainItemAddOns.ForEach(option => addOptionToMenu(option));
				addOnList.AddRange(mainItemAddOns.Select(x => new MrD.Menu.AddOnReference(x)));
			}
			return addOnList;

		}

		private List<MrD.Menu.Addon> MainItemFamilyMealAddOns(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Addon> options = new List<Addon>();

			MrD.Menu.Addon category = new MrD.Menu.Addon()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1, // [TODO] : Flesh out logic
				minimum_select = 0,  // [TODO] : Flesh out logic
				sku = _uniqueNumberGenerator.Next().ToString(), //[TODO] : Fleshout SKU name for Family Meal
				label = "Test" // [TODO] : Stefan Map Correctly : displayOrder == Constants.DisplayOrderKingSizeComboNuggets ? $"Nuggets" : $"Choose your burger - {name}",
			};

			foreach (var item in comboMealItems)
			{

				category.items.Add(new AddonItem()
				{
					id = _uniqueNumberGenerator.Next(),
					variant_id = 101, //[TODO:] Stefan Map To AddOnSection Variant ID
					sku = item.MenuRefId.ToString(),
					send_down_extras = true,
					send_down_options = true,
					//price = product.Title.Contains(Utilities.Constants.PlantBasedBurger) ? (float)product.Price - (float)addOnItem.RelatedProducts.FirstOrDefault().Price : 0
				});
			}
			options.Add(category);

			return options;
		}


		public double MainItemPricing(IGrouping<string, Meal> meal)
		{
			var burger = meal.Where(x => x.Name == "Medium Meal").SelectMany(x => x.ALaCarte.Prices.Select(x => x.Price)).Sum();
			var sides = meal.Where(x => x.Name == "Medium Meal").SelectMany(x => x.Sides.SelectMany(x => x.Prices.Where(x => x.PricingTier == 4).Select(x => x.Price))).Sum();
			var drinks = meal.Where(x => x.Name == "Medium Meal").SelectMany(x => x.Drinks.SelectMany(x => x.Prices.Where(x => x.PricingTier == 4).Select(x => x.Price))).Sum();
			return (double)burger + (double)sides + (double)drinks;
		}

		//private IEnumerable<Variant> CreateVariants(IGrouping<string, Meal> mainMenuItem, Item meal)
		//{
		//	var variants = new List<Variant>();
		//	foreach (var variation in mainMenuItem)
		//	{
		//		variants.Add(CreateVariant(variation, meal));
		//		if(variants is null)
		//			continue;

		//	}

		//	return variants;
		//}

		//private Variant CreateVariant(Meal meal, Item mainMealItem)
		//{
		//	var variantModifierGroups = new List<Modifier_Groups>();
		//	var variantModifierItems = new List<Item>();

		//	if (meal.ALaCarte is null)
		//		return null;


		//	var item = new Item()
		//	{
		//		id = meal.IsPromo ? $"{meal.ALaCarte.Name} {meal.Name}-{meal.Id} - Promo" : $"{meal.ALaCarte.Name} {meal.Name}-{menuItemId++}",
		//		title = new Title().CreateTitle($"{meal.ALaCarte.Name} {meal.Name}"),
		//		external_data = $"{menuItemId++}",
		//		//$"{product.ProductId}-{product.RelatedProducts.Where(x => x.DisplayOrder == 0).FirstOrDefault().RelatedProducts.FirstOrDefault().ProductId}"
		//		//: product.ProductId,
		//		price_info = new Price_Info
		//		{
		//			price = (int)Math.Truncate(VariantPricing(meal, mainMealItem))
		//		}
		//	};
		//	//burger modifiers
		//	if (meal.Name.Contains("Sandwich Only"))
		//	{
		//		var burgerModifiers = BurgerModifierItems(meal.ALaCarte.Condiments, meal.Name, item, meal.IsPromo);
		//		variantModifierItems.AddRange(burgerModifiers);
		//		variantModifierGroups.Add(CreateVariantModifierGroup(meal, burgerModifiers, item.title.translations.FirstOrDefault().Value));
		//	}

		//	if(!meal.Name.Contains("Sandwich Only"))
		//	{
		//		//burger modifiers
		//		var burgerModifiers = BurgerModifierItems(meal.ALaCarte.Condiments, meal.Name, item, meal.IsPromo);
		//		var sides = SideModifierItems(meal.Sides, meal.Name, item, meal.IsPromo);
		//		var drinks = DrinkModifierItems(meal.Drinks, meal.Name, item, meal.IsPromo);
		//		variantModifierItems.AddRange(burgerModifiers);
		//		variantModifierItems.AddRange(sides);
		//		variantModifierItems.AddRange(drinks);
		//		variantModifierGroups.Add(CreateVariantModifierGroup(meal, burgerModifiers, meal.Name));
		//		variantModifierGroups.Add(CreateVariantModifierGroup(meal, sides, meal.Name));
		//		variantModifierGroups.Add(CreateVariantModifierGroup(meal, drinks, meal.Name));
		//	}

		//	item.modifier_group_ids.ids.AddRange(variantModifierGroups.Select(x => x.id));
		//	return new Variant()
		//	{
		//		Item = item,
		//		ModifierGroups = variantModifierGroups,
		//		ModifierItems = variantModifierItems
		//	};
		//}

		//public double VariantPricing(Meal product, Item mainMeal)
		//{
		//	double price = 0;
		//	//var aLaCarte = product.Price != 0 && !Constants.Exclusions.Any(product.Title.Contains);
		//	//var meal =
		//	//	product.RelatedProducts.SelectMany(x => x.RelatedProducts).Any() && product.MainRelatedItem is not null ?
		//	//	product.RelatedProducts.SelectMany(x => x.RelatedProducts).Where(x => x.IsDefault).Concat(product.MainRelatedItem.RelatedProducts.Where(x => !x.IsDefault))
		//	//	: null;

		//	//var truncatedPrice = (int)Math.Truncate(product.PriceInRandsAndCents);

		//	//price = product.MealNoVariants || product.IsFamilyMeal ? 0
		//	//	: aLaCarte ? product.PriceInRandsAndCents - mainMeal.price_info.price
		//	//	: meal is null ? Math.Round((double)truncatedPrice - mainMeal.price_info.price, 0)
		//	//	: meal.Sum(x => x.PriceInRandsAndCents) - mainMeal.price_info.price;

		//	return Math.Round(price, 0, MidpointRounding.AwayFromZero);
		//}

		//private List<Item> BurgerModifierItems(CondimentsGroups condiments, string mealName, Item mainItem, bool isPromo)
		//{
		//	var variantModifierItems = new List<Item>();

		//	var items = condiments.Condiments.SelectMany(x => x.CondimentRefItems);

		//	foreach (var item in items)
		//	{
		//		var price = item.Prices.Select(x => x.Price).FirstOrDefault();
		//		var id = $"{mainItem.id} - {mealName} - {menuItemId++}";
		//		variantModifierItems.Add(new Item
		//		{
		//			id = id.Length < 255 ? id : id.Substring(0, 255),
		//			title = new Title().CreateTitle(item.Name),
		//			external_data = item.Id,
		//			price_info = new Price_Info
		//			{
		//				price = (int)Math.Round(price)
		//			}
		//		});
		//	}
		//	return variantModifierItems;
		//}

		//private List<Item> SideModifierItems(List<Sides> sides, string mealName, Item mainItem, bool isPromo)
		//{
		//	var variantModifierItems = new List<Item>();

		//	foreach (var side in sides)
		//	{
		//		var price = side.Prices.Select(x => x.Price).FirstOrDefault();
		//		var id = $"{mainItem.id} - {mealName} - {menuItemId++}";
		//		variantModifierItems.Add(new Item
		//		{
		//			id = id.Length < 255 ? id : id.Substring(0, 255),
		//			title = new Title().CreateTitle(side.Name),
		//			external_data = side.Id,
		//			price_info = new Price_Info
		//			{
		//				price = (int)Math.Round(price)
		//			}
		//		});
		//	}
		//	return variantModifierItems;
		//}

		//private List<Item> DrinkModifierItems(List<Drinks> drinks, string mealName, Item mainItem, bool isPromo)
		//{
		//	var variantModifierItems = new List<Item>();

		//	foreach (var drink in drinks)
		//	{
		//		var price = drink.Prices.Select(x => x.Price).FirstOrDefault();
		//		var id = $"{mainItem.id} - {mealName} - {menuItemId++}";
		//		variantModifierItems.Add(new Item
		//		{
		//			id = id.Length < 255 ? id : id.Substring(0, 255),
		//			title = new Title().CreateTitle(drink.Name),
		//			external_data = drink.Id,
		//			price_info = new Price_Info
		//			{
		//				price = (int)Math.Round(price)
		//			}
		//		});
		//	}
		//	return variantModifierItems;
		//}

		//private Modifier_Groups CreateVariantModifierGroup(Meal relatedProduct, List<Item> variantModifierItems, string productTitle)
		//{
		//	var id = $"{productTitle} - {relatedProduct.Name} - {menuItemId++}";
		//	return new Modifier_Groups()
		//	{
		//		id = id.Length < 255 ? id : id.Substring(0, 255),
		//		title = new Title { translations = new Dictionary<string, string>() { { "Title", $"{productTitle}-{menuItemId++}" } } },
		//		quantity_info = new Quantity_Info1()
		//		{
		//			quantity = new Quantity1()
		//			{
		//				min_permitted = 1,
		//				max_permitted = 1
		//			}
		//		},
		//		modifier_options = variantModifierItems.AsModifierOptions().ToList()
		//	};
		//}

		//private Modifier_Groups ModifierGroup(IEnumerable<Item> variants) => new Modifier_Groups()
		//{
		//	id = _uniqueNumberGenerator.Next().ToString(),
		//	title = new Title().CreateTitle("Select"),
		//	quantity_info = new Quantity_Info1()
		//	{
		//		quantity = new Quantity1()
		//		{
		//			min_permitted = 1,
		//			max_permitted = 1,
		//		}
		//	},
		//	modifier_options = variants.AsModifierOptions().ToList(),
		//};
	}
}
