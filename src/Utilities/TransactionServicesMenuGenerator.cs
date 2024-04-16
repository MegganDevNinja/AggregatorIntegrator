
using System.Text.RegularExpressions;
using Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Persistence;
using PoS;
using PoS.TransactionServices.DTO;
using TransactionServices;
using UberEats;
using UberEats.Menu;

namespace Utilities
{
	public class TransactionServicesMenuGenerator : TSMenuBase
	{
		private readonly UberService _uberService;
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly TransactionService _service;
		private readonly Repository _repository;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private int menuItemId = 1;
		private List<string> _excludedSections = new List<string>
		{
			"Promotions",
			"Desserts",
			"Hot Beverages",
			"Espresso Beverages"
		};
		private List<string> _includedSections = new List<string>
		{
			"Sides",
			"Beverages",
			"Shakes"
		};

		private List<string> sideGroups = new List<string>
		{
			"Crispy Chicken Wings",
			"Chicken Wings",
			"Nuggets",
			"Chicken Tenders",
			"Onion Rings",
			"Chilli Cheese Bites"
		};

		public TransactionServicesMenuGenerator(ILogger<TransactionServicesMenuGenerator> logger, OHEICSService service, TransactionService transactionService, UberService uberService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings, Repository repository) : base(logger, transactionService, menuGenerationSettings)
		{
			_uberService = uberService;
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

			var tsMenu = await GetTransactionServicesMenu();

			var menu = PopulateUberEatsMenu(tsMenu.Value);
			menu.menus.ForEach(y => y.service_availability = new List<Service_Availability>
			{
				new Service_Availability
				{
					day_of_week = "monday",
					time_periods = new List<Time_Periods>
					{
						new Time_Periods
						{
							start_time = "08:00",
							end_time = "22:00"
						}
					}
				}
			});
			var test = JsonConvert.SerializeObject(menu);
			var uploadMenu = await _uberService.UploadMenu(menu, "70e02b77-a8a0-4827-8c2f-2bc4eb964680");

			if (uploadMenu.IsSuccess)
				Console.WriteLine("Uber menu uploaded");

		}

		private UberEatsMenu PopulateUberEatsMenu(TSMenu tsMenu)
		{
			menuItemId = 1;
			var uberMenu = new UberEatsMenu()
			{
				display_options = new Display_Options()
				{
					disable_item_instructions = true
				}
			};

			var menu = new UberEats.Menu.Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()} - A" } } },
				id = "burgerKingMenu"
			};

			uberMenu.menus.Add(menu);
			var categories = new List<UberEats.Menu.Category>();

			var beverageExclusions = new Regex(@"\b(small|medium|large|peach|lemon)\b\s*", RegexOptions.IgnoreCase);

			//foreach (var section in tsMenu.Section.Where(x => !_excludedSections.Any(y => x.Title.Contains(y))))
			foreach (var section in tsMenu.Sections.Where(x => _includedSections.Any(y => x.Title.Contains(y)) && !x.Title.Contains("Hot Beverages") && !x.Title.Contains("Espresso Beverages")))
			{
				var entities = new List<Entity>();

				var groupedComboMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && !x.FamilyCombos.Any())
						.SelectMany(x => new[] { x.ALaCarte, x.MediumMeal, x.LargeMeal },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);

				if(section.Title == "Sides")
				{
					groupedComboMeals = groupedComboMeals
								.GroupBy(x => sideGroups.FirstOrDefault(sideGroup => x.Key.Contains(sideGroup)) ?? x.Key)
								.SelectMany(grp => grp.SelectMany(x => x.Select(item => new { grp.Key, Item = item })))
								.ToLookup(x => x.Key, x => x.Item);
				}

				

				var groupedFamilyComboMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.FamilyCombos.Any())
						.SelectMany(x => new[] { x.FamilyCombos },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal	
						);

				var groupedKidsJuniorMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KidsJuniorMeals.Any())
						.SelectMany(x => new[] { x.KidsJuniorMeals },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);

				var groupedKingBoxMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KingBoxMeals.Any())
						.SelectMany(x => new[] { x.KingBoxMeals },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);
				

				var beverages = section.Title == "Beverages" 
					? tsMenu.Beverages.Where(x => !x.Name.Contains("Shake")).GroupBy(x => beverageExclusions.Replace(x.Name, "").Trim()) :
					section.Title == "Shakes" 
					? tsMenu.Beverages.Where(x => x.Name.Contains("Shake")).GroupBy(x => beverageExclusions.Replace(x.Name, "").Trim())
					: new List<IGrouping<string, Drinks>>();

				if (!groupedFamilyComboMeals.Any() && !groupedKidsJuniorMeals.Any() && !groupedKingBoxMeals.Any())
				{
					foreach (var meal in groupedComboMeals)
					{
						if (meal.Key is null)
							continue;
						var mainItem = CreateMainItem(meal);
						//Large, medium, A la carte
						var variants = CreateVariants(meal, mainItem);
						if (variants.FirstOrDefault() is null)
							continue;
						//Main modifier group i.e. Select Meal Type
						var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

						mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
						uberMenu.modifier_groups.Add(modifierGroup);
						uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

						uberMenu.items.Add(mainItem);
						uberMenu.items.AddRange(variants.Select(x => x.Item));
						uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
						entities.Add(mainItem.AsEntity());
					}
				}
				foreach (var meal in groupedFamilyComboMeals)
				{
					var mainItem = CreateFamilyMainItem(meal);
					var variants = CreateFamilyMealVariants(meal, mainItem);
					var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

					mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
					uberMenu.modifier_groups.Add(modifierGroup);
					uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

					uberMenu.items.Add(mainItem);
					uberMenu.items.AddRange(variants.Select(x => x.Item));
					uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
					entities.Add(mainItem.AsEntity());
				}

				foreach(var meal in groupedKidsJuniorMeals)
				{
					if (meal.Key is null)
						continue;
					var mainItem = CreateFamilyMainItem(meal);
					//Large, medium, A la carte
					var variants = CreateKidsMealVariants(meal, mainItem);
					if (variants.FirstOrDefault() is null)
						continue;
					//Main modifier group i.e. Select Meal Type
					var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

					mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
					uberMenu.modifier_groups.Add(modifierGroup);
					uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

					uberMenu.items.Add(mainItem);
					uberMenu.items.AddRange(variants.Select(x => x.Item));
					uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
					entities.Add(mainItem.AsEntity());
				}
				foreach (var meal in groupedKingBoxMeals)
				{
					if (meal.Key is null)
						continue;
					var mainItem = CreateFamilyMainItem(meal);
					//Large, medium, A la carte
					var variants = CreateKidsMealVariants(meal, mainItem);
					if (variants.FirstOrDefault() is null)
						continue;
					//Main modifier group i.e. Select Meal Type
					var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

					mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
					uberMenu.modifier_groups.Add(modifierGroup);
					uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

					uberMenu.items.Add(mainItem);
					uberMenu.items.AddRange(variants.Select(x => x.Item));
					uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
					entities.Add(mainItem.AsEntity());
				}

				foreach(var beverage in beverages)
				{
					var mainItem = CreateBeveragesMainItem(beverage);
					//Large, medium, A la carte
					var variants = CreateBeverageVariants(beverage, mainItem);
					if (variants.FirstOrDefault() is null)
						continue;
					//Main modifier group i.e. Select Meal Type
					var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

					mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
					uberMenu.modifier_groups.Add(modifierGroup);
					uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

					uberMenu.items.Add(mainItem);
					uberMenu.items.AddRange(variants.Select(x => x.Item));
					uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
					entities.Add(mainItem.AsEntity());
				}

				categories.Add(new UberEats.Menu.Category
				{
					id = _uniqueNumberGenerator.Next().ToString(),
					title = new Title().CreateTitle(section.Title),
					entities = entities
				});
			}
			menu.category_ids.AddRange(categories.Select(x => x.id));
			uberMenu.categories.AddRange(categories);
			
			return uberMenu;
		}

		private Item CreateMainItem(IGrouping<string, Meal> meal)
		{
			return new Item
			{
				id = meal.Key,
				title = new Title().CreateTitle(meal.Key),
				description = new Description().CreateDescription(meal.FirstOrDefault().ALaCarte.Description),
				image_url = meal.FirstOrDefault().ALaCarte.ImageUrl,
				external_data = meal.FirstOrDefault().ALaCarte.MenuItemId,
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(MainItemPricing(meal))
				}
			};
		}

		private Item CreateFamilyMainItem(IGrouping<string, List<ComboGroups>> meal)
		{
			return new Item
			{
				id = meal.Key,
				title = new Title().CreateTitle(meal.Key),
				description = new Description().CreateDescription(meal.Select(x => x.Select(x => x.Description).FirstOrDefault()).FirstOrDefault()),
				image_url = meal.Select(x => x.Select(x => x.ImageUrl).FirstOrDefault()).FirstOrDefault(),
				external_data = meal.Select(x => x.Select(x => x.ComboMealId).FirstOrDefault()).FirstOrDefault(),
				price_info = new Price_Info
				{
					price = 28500
					//price = (int)Math.Truncate(MainItemPricing(meal))
				}
			};
		}

		private Item CreateBeveragesMainItem(IGrouping<string, Drinks> beverages)
		{
			return new Item
			{
				id = beverages.Key,
				title = new Title().CreateTitle(beverages.Key),
				description = new Description().CreateDescription(beverages.Select(x => x.Description).FirstOrDefault()),
				image_url = beverages.Select(x => x.ImageUrl).FirstOrDefault(),
				external_data = beverages.Select(x => x.MenuItemId).FirstOrDefault(),
				price_info = new Price_Info
				{
					price = 28500
					//price = (int)Math.Truncate(MainItemPricing(meal))
				}
			};
		}

		public double MainItemPricing(IGrouping<string, Meal> meal)
		{
			var burger = meal.Where(x => x.Name == "Medium Meal").SelectMany(x => x.ALaCarte.Prices.Select(x => x.PriceInRandsAndCents)).Sum();
			var sides = meal.Where(x => x.Name == "Medium Meal").SelectMany(x => x.Sides.SelectMany(x => x.Prices.Where(x => x.PricingTier == 4).Select(x => x.PriceInRandsAndCents))).Sum();
			var drinks = meal.Where(x => x.Name == "Medium Meal").SelectMany(x => x.Drinks.SelectMany(x => x.Prices.Where(x => x.PricingTier == 4).Select(x => x.PriceInRandsAndCents))).Sum();
			var price = burger + sides + drinks;
			if (price > 50000)
				return 40000;
			else
				return price;
		}

		private IEnumerable<Variant> CreateVariants(IGrouping<string, Meal> meals, Item mainMenuItem)
		{
			var variants = new List<Variant>();
			foreach (var variant in meals)
			{
				variants.Add(CreateVariant(variant, mainMenuItem));
				if(variants is null)
					continue;

			}

			return variants;
		}

		private Variant CreateVariant(Meal meal, Item mainMealItem)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();

			if (meal.ALaCarte is null)
				return null;


			var item = new Item()
			{
				id = meal.IsPromo ? $"{meal.ALaCarte.Name} {meal.Name}-{meal.Id} - Promo" : $"{meal.ALaCarte.Name} {meal.Name}-{menuItemId++}",
				title = new Title().CreateTitle($"{meal.ALaCarte.Name} {meal.Name}"),
				external_data = string.IsNullOrEmpty(meal.Id) ? meal.ALaCarte.MenuItemId : $"{meal.Id} - {meal.ALaCarte.MenuItemId}",
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(VariantPricing(meal, mainMealItem))
				}
			};
			//burger modifiers
			if (meal.Name.Contains("Only"))
			{
				foreach (var condimentGroup in meal.ALaCarte.CondimentGroups.Condiments)
				{
					var burgerModifiers = BurgerModifierItems(condimentGroup, meal.Name, item, meal.IsPromo);
					variantModifierItems.AddRange(burgerModifiers);
					variantModifierGroups.Add(CreateVariantModifierGroup(condimentGroup.Name, burgerModifiers, item.title.translations.FirstOrDefault().Value));
				}
			}

			if(!meal.Name.Contains("Only"))
			{
				foreach (var condimentGroup in meal.ALaCarte.CondimentGroups.Condiments)
				{
					//burger modifiers
					var burgerModifiers = BurgerModifierItems(condimentGroup, meal.Name, item, meal.IsPromo);
					variantModifierItems.AddRange(burgerModifiers);
					variantModifierGroups.Add(CreateVariantModifierGroup(condimentGroup.Name, burgerModifiers, meal.Name));
				}

				if (meal.Sides.Any())
				{
					var sides = SideModifierItems(meal.Sides, meal.Name, item, meal.IsPromo);
					variantModifierItems.AddRange(sides);
					variantModifierGroups.Add(CreateVariantModifierGroup(meal.Sides.FirstOrDefault().GroupName, sides, meal.Name));
				}

				if (meal.Drinks.Any())
				{
					var drinks = DrinkModifierItems(meal.Drinks, meal.Name, item, meal.IsPromo);
					variantModifierItems.AddRange(drinks);
					variantModifierGroups.Add(CreateVariantModifierGroup(meal.Drinks.FirstOrDefault().GroupName ?? string.Empty, drinks, meal.Name));
				}
			}

			item.modifier_group_ids.ids.AddRange(variantModifierGroups.Select(x => x.id));
			return new Variant()
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};
		}

		public double VariantPricing(Meal product, Item mainMeal)
		{
			double price = 0;
			//var aLaCarte = product.Price != 0 && !Constants.Exclusions.Any(product.Title.Contains);
			//var meal =
			//	product.RelatedProducts.SelectMany(x => x.RelatedProducts).Any() && product.MainRelatedItem is not null ?
			//	product.RelatedProducts.SelectMany(x => x.RelatedProducts).Where(x => x.IsDefault).Concat(product.MainRelatedItem.RelatedProducts.Where(x => !x.IsDefault))
			//	: null;

			//var truncatedPrice = (int)Math.Truncate(product.PriceInRandsAndCents);

			//price = product.MealNoVariants || product.IsFamilyMeal ? 0
			//	: aLaCarte ? product.PriceInRandsAndCents - mainMeal.price_info.price
			//	: meal is null ? Math.Round((double)truncatedPrice - mainMeal.price_info.price, 0)
			//	: meal.Sum(x => x.PriceInRandsAndCents) - mainMeal.price_info.price;

			return Math.Round(price, 0, MidpointRounding.AwayFromZero);
		}

		private List<Item> BurgerModifierItems(Condiments condiments, string mealName, Item mainItem, bool isPromo)
		{
			var variantModifierItems = new List<Item>();

			foreach (var item in condiments.CondimentRefItems)
			{	
				var price = item.Prices.Select(x => x.Price).FirstOrDefault();
				var id = $"{mainItem.id} - {mealName} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(item.Name),
					external_data = item.CondimentId,
					price_info = new Price_Info
					{
						price = (int)Math.Round(price)
					}
				});
				
			}
			return variantModifierItems;
		}

		private List<Item> SideModifierItems(List<Sides> sides, string mealName, Item mainItem, bool isPromo)
		{
			var variantModifierItems = new List<Item>();

			foreach (var side in sides)
			{
				var price = side.Prices.Select(x => x.Price).FirstOrDefault();
				var id = $"{mainItem.id} - {mealName} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(side.Name),
					external_data = side.MenuItemId,
					price_info = new Price_Info
					{
						price = (int)Math.Round(price)
					}
				});
			}
			return variantModifierItems;
		}

		private List<Item> DrinkModifierItems(List<Drinks> drinks, string mealName, Item mainItem, bool isPromo)
		{
			var variantModifierItems = new List<Item>();

			foreach (var drink in drinks)
			{
				var price = drink.Prices.Select(x => x.Price).FirstOrDefault();
				var id = $"{mainItem.id} - {drink.MenuItemId} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(drink.Name),
					external_data = drink.MenuItemId,
					price_info = new Price_Info
					{
						price = (int)Math.Round(price)
					}
				});
			}
			return variantModifierItems;
		}

		private Modifier_Groups CreateVariantModifierGroup(string relatedProduct, List<Item> variantModifierItems, string productTitle)
		{
			var id = $"{productTitle} - {relatedProduct} - {menuItemId++}";
			return new Modifier_Groups()
			{
				id = id.Length < 255 ? id : id.Substring(0, 255),
				title = new Title { translations = new Dictionary<string, string>() { { "Title", $"{relatedProduct}" } } },
				quantity_info = new Quantity_Info1()
				{
					quantity = new Quantity1()
					{
						min_permitted = 1,
						max_permitted = 1
					}
				},
				modifier_options = variantModifierItems.AsModifierOptions().ToList()
			};
		}

		private Modifier_Groups ModifierGroup(IEnumerable<Item> variants) => new Modifier_Groups()
		{
			id = _uniqueNumberGenerator.Next().ToString(),
			title = new Title().CreateTitle("Select"),
			quantity_info = new Quantity_Info1()
			{
				quantity = new Quantity1()
				{
					min_permitted = 1,
					max_permitted = 1,
				}
			},
			modifier_options = variants.AsModifierOptions().ToList(),
		};

		private List<Variant> CreateFamilyMealVariants(IGrouping<string, List<ComboGroups>> comboGroups, Item mainMenuItem)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();
			var variants = new List<Variant>();
			var item = new Item()
			{
				id = $"{mainMenuItem.title.translations.FirstOrDefault().Value} - {menuItemId++}",
				title = new Title().CreateTitle(mainMenuItem.title.translations.FirstOrDefault().Value),
				external_data = comboGroups.Select(x => x.Select(x => x.ComboMealId).FirstOrDefault()).FirstOrDefault(),
				//$"{product.ProductId}-{product.RelatedProducts.Where(x => x.DisplayOrder == 0).FirstOrDefault().RelatedProducts.FirstOrDefault().ProductId}"
				//: product.ProductId,
				price_info = new Price_Info
				{
					price = 0
					//price = (int)Math.Truncate(VariantPricing(meal, mainMealItem))
				}
			};
			foreach (var group in comboGroups.SelectMany(x => x))
			{
				//Burgers
				var burgers = VariantModifierItems(group);
				variantModifierItems.AddRange(burgers);
				variantModifierGroups.Add(CreateVariantModifierGroup(group.Name, burgers, item.title.translations.FirstOrDefault().Value));

				foreach (var modifier in group.ComboMealItems)
				{
					foreach (var condiment in modifier.CondimentsGroups.Condiments)
					{
						var burgerModifiers = BurgerModifierItems(condiment, mainMenuItem.title.translations.FirstOrDefault().Value, mainMenuItem, false);
						variantModifierItems.AddRange(burgerModifiers);
						variantModifierGroups.Add(CreateVariantModifierGroup(condiment.Name, burgerModifiers, item.title.translations.FirstOrDefault().Value));

						burgers.Where(x => x.title.translations.FirstOrDefault().Value == modifier.MenuItemName).Select(x => x.modifier_group_ids.ids).FirstOrDefault()
									.Add(variantModifierGroups.Where(x => x.title.translations.FirstOrDefault().Value == condiment.Name)
									.Select(x => x.id).FirstOrDefault());
					}
				}
			}

			item.modifier_group_ids.ids.AddRange(variantModifierGroups.Where(x => x.modifier_options.Count() <= 3 && x.quantity_info.quantity.max_permitted == 1).Select(x => x.id));

			var variant = new Variant()
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};
			variants.Add(variant);
			return variants;
		}

		private List<Variant> CreateKidsMealVariants(IGrouping<string, List<ComboGroups>> comboGroups, Item mainMenuItem)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();
			var variants = new List<Variant>();
			var item = new Item()
			{
				id = $"{mainMenuItem.title.translations.FirstOrDefault().Value} - {menuItemId++}",
				title = new Title().CreateTitle(mainMenuItem.title.translations.FirstOrDefault().Value),
				external_data = comboGroups.Select(x => x.Select(x => x.ComboMealId).FirstOrDefault()).FirstOrDefault(),
				//$"{product.ProductId}-{product.RelatedProducts.Where(x => x.DisplayOrder == 0).FirstOrDefault().RelatedProducts.FirstOrDefault().ProductId}"
				//: product.ProductId,
				price_info = new Price_Info
				{
					price = 0
					//price = (int)Math.Truncate(VariantPricing(meal, mainMealItem))
				}
			};

			foreach(var burger in comboGroups.SelectMany(x => x).Where(x => x.IsKingBoxMainItem))
			{
				foreach (var condimentGroup in burger.ComboMealItems.FirstOrDefault().CondimentsGroups.Condiments)
				{
					var burgerModifiers = BurgerModifierItems(condimentGroup, burger.Name, mainMenuItem, false);
					variantModifierItems.AddRange(burgerModifiers);
					variantModifierGroups.Add(CreateVariantModifierGroup(condimentGroup.Name, burgerModifiers, item.title.translations.FirstOrDefault().Value));
				}
			}

			foreach (var group in comboGroups.SelectMany(x => x).Where(x => !x.IsMainItem))
			{
				//Burgers
				var burgers = VariantModifierItems(group);
				variantModifierItems.AddRange(burgers);
				variantModifierGroups.Add(CreateVariantModifierGroup(group.Name, burgers, item.title.translations.FirstOrDefault().Value));
			}

			item.modifier_group_ids.ids.AddRange(variantModifierGroups.Select(x => x.id));

			var variant = new Variant()
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};
			variants.Add(variant);
			return variants;
		}

		private IEnumerable<Variant> CreateBeverageVariants(IGrouping<string, Drinks> beverages, Item mainMenuItem)
		{
			var variants = new List<Variant>();
			foreach (var variant in beverages)
			{
				variants.Add(CreateBeverageVariant(variant, mainMenuItem));
				if (variants is null)
					continue;

			}

			return variants;
		}

		private Variant CreateBeverageVariant(Drinks beverage, Item mainMenuItem)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();
			var item = new Item()
			{
				id = $"{beverage.Name} - {menuItemId++}",
				title = new Title().CreateTitle(beverage.Name),
				external_data = beverage.MenuItemId,
				//$"{product.ProductId}-{product.RelatedProducts.Where(x => x.DisplayOrder == 0).FirstOrDefault().RelatedProducts.FirstOrDefault().ProductId}"
				//: product.ProductId,
				price_info = new Price_Info
				{
					price = 0
					//price = (int)Math.Truncate(VariantPricing(meal, mainMealItem))
				}
			};

			return new Variant()
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};
		}

		private List<Item> VariantModifierItems(ComboGroups variantGroup)
		{
			var variantModifierItems = new List<Item>();

			var items = variantGroup.ComboMealItems;

			//var defaultPrice = items.Where(x => x.IsDefault).Select(x => x.PriceInRandsAndCents).FirstOrDefault();

			foreach (var item in items)
			{
				var price = item.Prices.Select(x => x.Price).FirstOrDefault();
				var id = $"{variantGroup.Name} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(item.MenuItemName),
					//external_data = item.ProductId,
					price_info = new Price_Info
					{
						price = 0
						//price = item.IsDefault || price - defaultPrice < 0
						//? 0
						//: (int)Math.Round(price - defaultPrice)
					}
				});
				
			}
			return variantModifierItems;
		}


	}
}
