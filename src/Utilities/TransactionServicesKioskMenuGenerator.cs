using System.Text.RegularExpressions;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using Kiosk.Menu;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Persistence;
using PoS;
using PoS.TransactionServices.DTO;
using TransactionServices;
using Utilities.Models;
using Item = Kiosk.Menu.Item;
using Section = Kiosk.Menu.Section;

namespace Utilities
{
	public class TransactionServicesKioskMenuGenerator : TSMenuBase
	{
		//private readonly MrDRSSPService _mrdService;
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
			"Promotions"
		};

		private List<string> _includedSections = new List<string>
		{
				//"Whoppers",
				//"Sides",
				"Beverages",
				"Shakes",
				//"Beef Burgers",
				//"Chicken Burgers",
				//"Family Meals",
				//"King's Chicken",
				//"Kids Junior Meals",
				"Desserts",
				"Hot Beverages",
				"Espresso Beverages"
		};

		private Dictionary<int, string> _displayOrder = new Dictionary<int, string>
		{
			{2, "Whoppers" },
			{6,"Sides" },
			{8, "Beverages" },
			{7, "Shakes" },
			{3, "Beef Burgers" },
			{4, "Chicken Burgers" },
			{0 ,"King's Chicken" },
			{1, "Family Meals" },
			{5, "Kids Junior Meals" }

		};


		private List<string> sideGroups = new List<string>
		{
			"Chicken Wings",
			"Crispy Chicken Wings",
			"Nuggets",
			"Chicken Tenders",
			"Onion Rings",
			"Chilli Cheese Bites"
		};

		public TransactionServicesKioskMenuGenerator(ILogger<TransactionServicesKioskMenuGenerator> logger, OHEICSService service, TransactionService transactionService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings, Repository repository) : base(logger, transactionService, menuGenerationSettings)
		{
			_blobStorageClient = blobStorageClient;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
			_repository = repository;
		}


		public async Task<Result<string>> MenuGenerator(string storeId)
		{
			var signIn = new SignInHostedService(_service);
			await signIn.StartAsync(CancellationToken.None);

			var tsMenu = await GetTransactionServicesMenu(storeId, "701"); // Map StoreId in config to Store Idin MenuSumarry call

			return JsonConvert.SerializeObject(PopulateKioskMenu(tsMenu.Value));
		}

		private KioskMenu PopulateKioskMenu(TSMenu tsMenu, string menuType = "test")
		{
			var beverageExclusions = new Regex(@"\b(small|medium|large|peach|lemon|tall|short|single|double)\b\s*", RegexOptions.IgnoreCase);

			var dessertExclusions = new Regex(@"\b(small|medium|large)\b\s*", RegexOptions.IgnoreCase);

			menuItemId = 1;
			var mrdMenu = new KioskMenu
			{
				name = $"{MenuName} - {menuType}",
				menu_type = menuType
			};

			foreach (var section in tsMenu.Sections.Where(x => _includedSections.Any(y => x.Title.Contains(y))))
			{
				var menuSection = new Section() { name = section.Title, sku = _uniqueNumberGenerator.Next().ToString() };

				var groupedComboMeals = tsMenu.ComboMeals
						.Where(x => x != null && section.SectionItems.Any(y => y.ItemName == x.Name) && !x.FamilyCombos.Any() && !x.KingBoxMeals.Any() && !x.KidsJuniorMeals.Any())
						.SelectMany(x => new[] { x.ALaCarte, x.MediumMeal, x.LargeMeal },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);

				if (section.Title == "Sides")
				{

					groupedComboMeals = groupedComboMeals
								.GroupBy(x =>
								{
									var matchingGroups = sideGroups.Where(sideGroup => x.Key.Contains(sideGroup));
									return matchingGroups.Any() ? matchingGroups.OrderByDescending(g => g.Length).First() : x.Key;
								})
								.SelectMany(grp => grp.SelectMany(x => x.Select(item =>
								{
									item.Name = $"{x.Key} {item.Name.Replace(x.Key, "")}";
									return new { grp.Key, Item = item };
								})))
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

				var groupedKingBoxComboMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KingBoxMeals.Any())
						.SelectMany(x => new[] { x.KingBoxMeals },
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

				var beverages = section.Title switch
				{
					"Shakes" => tsMenu.Beverages
									.Where(x => x.DrinkType == "Shake")
									.GroupBy(x => beverageExclusions.Replace(x.Name, "").Trim()),
					"Beverages" => tsMenu.Beverages
									.Where(x => x.DrinkType == "Beverages")
									.GroupBy(x => beverageExclusions.Replace(x.Name, "").Trim()),
					"Hot Beverages" => tsMenu.Beverages
									.Where(x => x.DrinkType == "Hot Beverages")
									.GroupBy(x => beverageExclusions.Replace(x.Name, "").Trim()),
					"Espresso Beverages" => tsMenu.Beverages
									.Where(x => x.DrinkType == "Espresso Beverages")
									.GroupBy(x => beverageExclusions.Replace(x.Name, "").Trim()),
					_ => new List<IGrouping<string, Drinks>>()
				};


				var desserts = tsMenu.Desserts.Where(x => x != null && section.SectionItems.Any(y => y.ItemName == x.Name)).GroupBy(x => dessertExclusions.Replace(x.Name, "").Trim());

				foreach (var meal in groupedComboMeals)
				{
					menuSection.items.Add(new Item
					{
						name = meal.Key,
						id = _uniqueNumberGenerator.Next(),
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = meal.FirstOrDefault()?.ALaCarte.ImageUrl,
						visible = true,
						description = meal.FirstOrDefault()?.ALaCarte.Description,
						variants = meal.Select(x => new Kiosk.Menu.Variant
						{
							name = !x.Name.Contains(meal.Key) ? $"{meal.Key} {x.Name}" : $"{x.Name}",
							id = _uniqueNumberGenerator.Next(),
							price = (float)MainItemPricing(x),
							sku = x.ALaCarte?.MenuItemId,
							_default = x.Name == "Medium Meal" ? true : false,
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

				if (beverages.Any())
				{
					foreach (var drink in beverages)
					{
						menuSection.items.Add(new Item
						{
							name = drink.Key,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							image_url = drink.FirstOrDefault()?.ImageUrl,
							visible = true,
							description = drink.FirstOrDefault()?.Description,
							variants = drink.Select(x => new Kiosk.Menu.Variant
							{
								name = !x.Name.Contains(drink.Key) ? $"{drink.Key} {x.Name}" : $"{x.Name}",
								id = _uniqueNumberGenerator.Next(),
								price = x.Prices.Any() ? (float)x.Prices.FirstOrDefault()?.Price : (float)0.00,
								sku = x.MenuItemId,
								_default = x.Name.Contains("Small") ? true : false,
							}).ToList()
						});
					}
					if (menuSection.items.Any())
					{
						mrdMenu.sections.Add(menuSection);
						mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
					}
				}

				if (desserts.Any())
				{
					foreach (var dessert in desserts)
					{
						menuSection.items.Add(new Item
						{
							name = dessert.Key,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							image_url = dessert.FirstOrDefault()?.ImageUrl,
							visible = true,
							description = dessert.FirstOrDefault()?.Description,
							variants = dessert.Select(x => new Kiosk.Menu.Variant
							{
								name = !x.Name.Contains(dessert.Key) ? $"{dessert.Key} {x.Name}" : $"{x.Name}",
								id = _uniqueNumberGenerator.Next(),
								price = x.Prices.Any() ? (float)x.Prices.FirstOrDefault()?.Price : (float)0.00,
								sku = x.MenuItemId
							}).ToList()
						});
					}
					if (menuSection.items.Any())
					{
						mrdMenu.sections.Add(menuSection);
						mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
					}
				}

				if (groupedKidsJuniorMeals.Any())
				{
					foreach (var meal in groupedKidsJuniorMeals)
					{
						var kidMealsFlattened = meal.SelectMany(x => x).ToList();
						var test = kidMealsFlattened.Where(x => x.Name.Contains("Sides") || x.Name.Contains("Fries") || x.Name.Contains("Drink")).ToList();
						menuSection.items.Add(new Item
						{
							name = meal.Key,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							description = meal.FirstOrDefault()?.FirstOrDefault()?.Description,
							visible = true,
							image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
							variants = meal.Select(x => new Kiosk.Menu.Variant
							{
								name = meal.Key,
								id = _uniqueNumberGenerator.Next(),
								price = (float)AltenrativeMainItemPricing(x),
								sku = "Needs to be passed in", // [TODO:] Stefan Map correctly
								options = CreateKidsMealOption(test, (m) => mrdMenu.options.Add(m))
							}).ToList()
						});
					}

					if (menuSection.items.Any())
					{
						mrdMenu.sections.Add(menuSection);
						mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
					}

				}

				if (groupedKingBoxComboMeals.Any())
				{
					foreach (var meal in groupedKingBoxComboMeals)
					{
						menuSection.items.Add(new Item
						{
							name = meal.Key,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							description = meal.FirstOrDefault()?.FirstOrDefault()?.Description,
							visible = true,
							image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
							variants = meal.Select(x => new Kiosk.Menu.Variant
							{
								name = meal.Key,
								id = _uniqueNumberGenerator.Next(),
								price = (float)AltenrativeMainItemPricing(x), // [TODO:] Stefan Family Meal Price Calc
								sku = "Needs to be passed in", // [TODO:] Stefan Map correctly
								options = CreateKingBoxMealOption(x, (m) => mrdMenu.options.Add(m))
							}).ToList()
						});
					}

					if (menuSection.items.Any())
					{
						mrdMenu.sections.Add(menuSection);
						mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
					}

				}

				if (groupedFamilyComboMeals.Any())
				{
					//Family Meals Logic
					var addOnSection = CreateAddOnSection();

					foreach (var familyMeal in groupedFamilyComboMeals)
					{
						var familyMealFlattened = familyMeal.SelectMany(x => x);
						var options = familyMealFlattened.Where(x => x.Name.Contains("Fries") || x.Name.Contains("Drink")).ToList();
						var addOns = familyMealFlattened.Except(options).ToList();

						var testDictionary = new Dictionary<string, int>();

						menuSection.items.Add(new Item
						{
							name = familyMeal.Key,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							image_url = familyMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
							description = familyMeal.FirstOrDefault()?.FirstOrDefault()?.Description,
							visible = true,
							variants = familyMeal.Select(x => new Kiosk.Menu.Variant
							{
								name = familyMeal.Key,
								id = _uniqueNumberGenerator.Next(),
								price = (float)MainFamilyMealItemPricing(x),
								sku = "Needs to be passed in", // [TODO:] Stefan Map correctly
								options = CreateFamilyMealOption(options, (m) => mrdMenu.options.Add(m)),
								addons = CreateFamilyMealAddOn(addOns, (m) => mrdMenu.addons.Add(m)),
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
									testDictionary.TryAdd(x.MenuRefId, variantID);
									return new Kiosk.Menu.Variant
									{
										name = x.MenuItemName,
										id = variantID,
										price = (int)Math.Truncate(MainAddOnItemPricing(x)),//(x != null && x.Prices.Any()) ? (float)x?.Prices?.FirstOrDefault().Price : (float)0.01,//[TODO]:  Setup Pricing logic
										sku = x?.MenuRefId.ToString(), //[TODO]: Need to look into this ID
																	   //Options: Modiefier Groups
										options = CreateAddOnVarientOption(x, (m) => mrdMenu.options.Add(m)),
										visible = true

									};
								}
								).ToList()

							});
						}

						mrdMenu.addons.ForEach(x =>
						{
							x.items.ForEach(item =>
							{
								_ = testDictionary.TryGetValue(item.sku, out var newValue) ? item.variant_id = newValue : item.variant_id = 0;
							});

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

				}


			}

			//var jsonObject = JsonConvert.SerializeObject(mrdMenu);
			//var filePath = @"C:\Users\stefan\Desktop\MenuGeneratorOutput\output.txt";
			//System.IO.File.WriteAllText(filePath, jsonObject);

			foreach (var option in mrdMenu.options)
			{
				if (!option.items.Any())
				{
					Console.WriteLine($"Option: {option} item is empty");
				}
			}

			//SetDisplay Order
			mrdMenu.sections.ForEach(x => x.orderindex = _displayOrder.FirstOrDefault(y => y.Value == x.name).Key);
			mrdMenu.sections = mrdMenu.sections.OrderBy(x => x.orderindex).ToList();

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

		private List<Kiosk.Menu.OptionReference> CreateVarientOption(Meal meal, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			var mainItemOptions = meal.ALaCarte != null ? MainItemOptions(meal.ALaCarte.CondimentGroups, meal.Sides, meal.Drinks, meal.Name) : new List<Option>();
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			return optionList;

		}

		private List<Kiosk.Menu.OptionReference> CreateAddOnVarientOption(ComboMealItems comboMeal, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			var mainItemOptions = comboMeal != null ? MainItemOptions(comboMeal.CondimentsGroups, null, null, comboMeal.MenuItemName) : new List<Option>();
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			return optionList;

		}

		private List<Kiosk.Menu.OptionReference> CreateFamilyMealOption(List<ComboGroups> comboGroups, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			foreach (var item in comboGroups)
			{
				var mainItemOptions = comboGroups != null ? MainItemFamilyMealOptions(item.ComboMealItems, item.Name) : new List<Option>();
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			}
			return optionList;

		}

		private List<Kiosk.Menu.OptionReference> CreateKidsMealOption(List<ComboGroups> comboGroups, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			foreach (var item in comboGroups)
			{
				var mainItemOptions = comboGroups != null ? MainItemKidsMealOptions(item.ComboMealItems, item.Name) : new List<Option>();
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			}
			return optionList;

		}

		private List<Kiosk.Menu.OptionReference> CreateKingBoxMealOption(List<ComboGroups> comboGroups, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			foreach (var item in comboGroups)
			{
				var mainItemOptions = new List<Option>();
				if (item.IsKingBoxMainItem)
				{
					mainItemOptions = MainCondimentItemKingBoxMealOptions(item.ComboMealItems.FirstOrDefault().CondimentsGroups, item.Name);
				}
				else
				{
					mainItemOptions = MainItemKingBoxMealOptions(item.ComboMealItems, item.Name);

				}
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			}

			return optionList;
		}


		private List<Kiosk.Menu.Option> MainItemOptions(CondimentsGroups condimentsGroups, List<Sides>? sides, List<Drinks>? drinks, string mealName, bool isFamilyMeal = false)
		{
			List<Option> options = new List<Option>();

			foreach (var condiments in condimentsGroups.Condiments)
			{
				if (string.IsNullOrEmpty(condiments.Name))
				{
					continue;
				}
				Kiosk.Menu.Option category = new Kiosk.Menu.Option()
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
							sku = condimentItem?.CondimentId,
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.00,
						});
					}

				}
				options.Add(category);

			}
			if (sides is not null && sides.Any())
			{

				Kiosk.Menu.Option sideOption = new Kiosk.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = $"Standard Sides {mealName}",
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.Next().ToString(),
					label = $"Choose a {mealName.Substring(0, mealName.IndexOf(" ")).ToLower()} side"
				};
				var defaultPrice = sides.Any(x => x.IsDefault) ? sides.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.Price : (decimal)0.00;

				foreach (var side in sides)
				{
					sideOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = side?.Name,
						sku = side?.Id ?? _uniqueNumberGenerator.Next().ToString(),
						_default = side.IsDefault,
						price = side.Prices.Any() ? (side.IsDefault ? 0.00F : (float)side.Prices?.FirstOrDefault()?.Price - (float)defaultPrice) : (float)0.00
					});
				}

				options.Add(sideOption);
			}

			if (drinks is not null && drinks.Any())
			{

				Kiosk.Menu.Option drinkOption = new Kiosk.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = $"Standard Drinks {mealName}",
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.Next().ToString(),
					label = $"Choose a {mealName.Substring(0, mealName.IndexOf(" ")).ToLower()} drink"
				};
				var defaultPrice = drinks.Any(x => x.IsDefault) ? drinks.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.Price : (decimal)0.00;

				foreach (var drink in drinks)
				{
					drinkOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = drink?.Name,
						sku = drink?.Id ?? _uniqueNumberGenerator.Next().ToString(),
						_default = drink.IsDefault,
						price = drink.Prices.Any() ? (drink.IsDefault ? 0.00F : (float)drink.Prices?.FirstOrDefault()?.Price - (float)defaultPrice) : (float)0.00
					});
				}

				options.Add(drinkOption);
			}

			return options;
		}

		private List<Kiosk.Menu.Option> MainItemKingBoxMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Option> options = new List<Option>();

			Kiosk.Menu.Option category = new Kiosk.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = _uniqueNumberGenerator.Next().ToString(), //[TODO] : Fleshout SKU name for Family Meal
				label = mealName
			};
			var lowestDefaultMeal = FindLowestDefaultItem(comboMealItems) ?? "Default";
			var defaultPrice = comboMealItems.Any(x => x.Tags.Any(x => x.Contains(lowestDefaultMeal))) ? comboMealItems.Where(x => x.Tags.Any(x => x.Contains(lowestDefaultMeal))).FirstOrDefault()?.Prices.FirstOrDefault()?.Price : (decimal)0.00;

			foreach (var item in comboMealItems)
			{

				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = item?.MenuRefId.ToString(),
					//_default =  
					price = item.Tags is null || !item.Tags.Any(x => x.Contains(lowestDefaultMeal)) ? (float)item?.Prices?.FirstOrDefault()?.Price - (float)defaultPrice : (float)0.00, //[TODO] : Stefan Come back to this
				});
			}
			options.Add(category);

			return options;
		}

		private List<Kiosk.Menu.Option> MainCondimentItemKingBoxMealOptions(CondimentsGroups condimentsGroups, string mealName)
		{
			List<Option> options = new List<Option>();
			foreach (var condiments in condimentsGroups.Condiments)
			{
				if (string.IsNullOrEmpty(condiments.Name))
				{
					continue;
				}
				Kiosk.Menu.Option category = new Kiosk.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = 10, // [TODO] : Flesh out logic
					minimum_select = 0,  // [TODO] : Flesh out logic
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
							sku = condimentItem?.CondimentId,
							//_default = option.IsDefault,
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.01,
						});

					}
				}
				options.Add(category);
			}

			return options;
		}

		private List<Kiosk.Menu.Option> MainItemKidsMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Option> options = new List<Option>();

			Kiosk.Menu.Option category = new Kiosk.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = _uniqueNumberGenerator.Next().ToString(), //[TODO] : Fleshout SKU name for Family Meal
				label = (mealName.ToLower().Contains("side") || mealName.ToLower().Contains("fries")) ? "Choose a side" : "Choose a drink"
			};

			var defaultPrice = comboMealItems.Any(x => x.Tags.Any(x => x.Contains("Default"))) ? comboMealItems.Where(x => x.Tags.Any(x => x.Contains("Default"))).FirstOrDefault()?.Prices.FirstOrDefault()?.Price : (decimal)0.00;

			foreach (var item in comboMealItems)
			{

				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = item?.MenuRefId.ToString(),
					_default = item.Tags is not null ? item.Tags.Any(x => x.Contains("Default")) : false,
					price = item.Tags is null || !item.Tags.Any(x => x.Contains("Default")) ? (float)item?.Prices?.FirstOrDefault()?.Price - (float)defaultPrice : (float)0.00, //[TODO] : Stefan Relook into this should be a better way
				});
			}
			options.Add(category);

			return options;
		}

		private List<Kiosk.Menu.Option> MainItemFamilyMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Option> options = new List<Option>();

			Kiosk.Menu.Option category = new Kiosk.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = _uniqueNumberGenerator.Next().ToString(), //[TODO] : Fleshout SKU name for Family Meal
				label = mealName.ToLower().Contains("fries") ? $"Choose a fries size" : "Choose a 2L drink"
			};

			var lowestDefaultMeal = FindLowestDefaultItem(comboMealItems);

			foreach (var item in comboMealItems)
			{

				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = item?.MenuRefId.ToString(),
					_default = item.Tags is not null ? item.Tags.Any(x => x.Contains(lowestDefaultMeal)) : false,
					price = item.Tags is not null && !item.Tags.Any(x => x.Contains(lowestDefaultMeal)) ? (float)item?.Prices?.FirstOrDefault()?.Price : (float)0.00,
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
				addOnList.AddRange(mainItemAddOns.Select(x => new Kiosk.Menu.AddOnReference(x)));
			}
			return addOnList;

		}

		private List<Kiosk.Menu.Addon> MainItemFamilyMealAddOns(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Addon> options = new List<Addon>();

			Kiosk.Menu.Addon category = new Kiosk.Menu.Addon()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = mealName.Contains("Nuggets") ? "Nuggets" : $"Choose your burger - {mealName}", // [TODO] : Stefan Map Correctly : displayOrder == Constants.DisplayOrderKingSizeComboNuggets ? $"Nuggets" : $"Choose your burger - {name}",
				price_modifier = "0"
			};

			foreach (var item in comboMealItems)
			{
				if (item.Prices is not null)
				{
					category.items.Add(new AddonItem()
					{
						id = _uniqueNumberGenerator.Next(),
						variant_id = 0,
						sku = item.MenuRefId.ToString(),
						send_down_extras = true,
						send_down_options = true,
						price = 0.00F

					});
				}
			}
			options.Add(category);

			return options;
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
			meal.ForEach(x =>
			{
				if (x.IsMainItem)
				{
					total += (decimal)x.ComboMealItems.FirstOrDefault().Prices?.FirstOrDefault()?.Price;
				}
				else
				{
					total += (decimal)x.ComboMealItems.Where(x => x.Tags.Any(x => x.Contains("Default"))).Select(x => x.Prices?.FirstOrDefault()).FirstOrDefault()?.Price;
				}
			});

			return (double)total;
		}

		public double MainFamilyMealItemPricing(List<ComboGroups> meal)
		{
			var totalFamilyMeal = 0.00;

			meal.Select(x =>
			{
				totalFamilyMeal += (double)x.ComboMealItems.FirstOrDefault().Prices.FirstOrDefault().Price;
				return totalFamilyMeal;
			}).ToList();


			return totalFamilyMeal;
		}

		public double MainAddOnItemPricing(ComboMealItems meal)
		{
			var total = meal.Prices.Select(x => x.Price).Sum();

			return (double)total;
		}

		public static string? FindLowestDefaultItem(IEnumerable<ComboMealItems> comboMealItems)
		{
			Regex regex = new Regex(@"\d+");

			return comboMealItems
		   .Where(item => item != null && item.Tags != null)
		   .SelectMany(item => item.Tags.Where(tag => tag != null))
		   .Select(tag => new
		   {
			   Tag = tag,
			   Match = regex.Match(tag)
		   })
		   .Where(x => x.Match.Success && int.TryParse(x.Match.Value, out int num))
		   .OrderBy(x => x.Match.Value)
		   .Select(x => x.Tag)
		   .FirstOrDefault();
		}

	}
}
