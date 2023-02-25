using System.Data;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;
using PoS.OHEICS.Order;
using UberEats;
using UberEats.Menu;



namespace Utilities
{
	internal class UberMenuGenerator : MenuBase
	{
		private readonly UberEatsService _uberService;
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly OHEICSService _service;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();

		public UberMenuGenerator(ILogger<UberMenuGenerator> logger, OHEICSService service, UberEatsService uberService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, service)
		{
			_uberService = uberService;
			_blobStorageClient = blobStorageClient;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = service;
			_logger = logger;
		}

		public async Task CreateUberEatsMenu(string storeId, string imageBaseUrl)
		{
			//loop through all stores
			var menu = await GenerateUberEatsMenu(storeId, imageBaseUrl, OrderAggregator.UberEats);
			await _uberService.UploadMenu(menu, "70e02b77-a8a0-4827-8c2f-2bc4eb964680");
		}

		public async Task<UberEatsMenu> GenerateUberEatsMenu(string storeId, string imageBaseUrl, OrderAggregator orderAggregator)
		{
			var menuItems = await MenuItems(storeId,
											orderAggregator,
											(p) =>
											true);

			var availableImageFiles = await _blobStorageClient.FileNames().ToListAsync();

			return await PopulateUberEatsMenu(menuItems.Value, availableImageFiles, storeId);
		}

		public enum EEntityType
		{
			ITEM,
			MODIFIER_GROUP
		}

		private Item CreateMainItem(IGrouping<string, Product> productGroup, IEnumerable<string> fileNames, string sectionTitle)
		{
			var alLaCartePrice = productGroup.Where(x => !x.IsMeal).Any() ? productGroup?.Where(x => !x.IsMeal).Select(x => x.Price).Min() * 100 : 0;

			return new Item
			{
				id = _uniqueNumberGenerator.Next().ToString(),
				title = new Title().CreateTitle(productGroup.Key),
				description = new Description().CreateDescription(productGroup.OrderBy(x => x.Description.Length).Last().Description),
				image_url = CreateImageUrl(FindMatchingFileName(productGroup, fileNames)),
				price_info = new Price_Info()
				{
					price = productGroup.Count() == 1 || productGroup.Count() == 2 ? productGroup.Where(x => x.IsMeal)
										.Select(x => MinimumPrice(x, productGroup.Count() == 1, sectionTitle == "Sides"))
										.Concat(productGroup.Where(x => !x.IsMeal).Select(x => GetPriceForOneProduct(x.Price)))
										.Min()
										: sectionTitle == "Sides" && productGroup.Any(x => x.IsMeal) ? 0
										: productGroup.Key == "Vegan Nuggets" ? 0
										: (int)alLaCartePrice
				},
				external_data = productGroup.Select(x => x.ProductId).FirstOrDefault()
			};
		}

		private async Task<UberEatsMenu> PopulateUberEatsMenu(IEnumerable<IGrouping<string, Product>> products, List<string> availableImageFiles, string storeId)
		{

			var uberMenu = new UberEatsMenu()
			{
				display_options = new Display_Options()
				{
					disable_item_instructions = true
				}
			};

			var menu = new UberEats.Menu.Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", MenuName } } },
				id = "burgerKingMenu",
				service_availability = await GetStoreAvailibility(storeId),
				
			};
			
			uberMenu.menus.Add(menu);
			var categories = new List<UberEats.Menu.Category>();

			foreach (var section in _menuGenerationSettings.SectionMappings)
			{
				// We want to work with the product groups, so we actually dont care about the items in config, we just want to make sure we only have a list
				// of items that appear in the config
				var sourceItems = products.Join(  //from
											section.Items,
											//key for the left side of the join
											(productGroup) => productGroup.Key,
											//key for right side of the join
											(productName) => productName,
											// what we want to return is only the list if <IGrouping>
											(productGroup, productName) => productGroup);

				var entities = new List<UberEats.Menu.Entity>();

				foreach (var sourceItem in sourceItems)
				{
					//i.e. Whopper
					var mainItem = CreateMainItem(sourceItem, availableImageFiles, section.Title);
					 
					//Large, medium, A la carte
					var variants = CreateVariants(sourceItem, section.Title, mainItem);

					//Main modifier group i.e. Select Meal Type
					var modifierGroup = ModifierGroup(variants.Select(x => x.Item));

					
					mainItem.modifier_group_ids.ids.Add(modifierGroup.id);
					uberMenu.modifier_groups.Add(modifierGroup);
					uberMenu.modifier_groups.AddRange(variants.SelectMany(x => x.ModifierGroups));

					uberMenu.items.Add(mainItem);
					uberMenu.items.AddRange(variants.Select(x=>x.Item));
					uberMenu.items.AddRange(variants.SelectMany(x => x.ModifierItems));
					entities.Add(mainItem.AsEntity());
				}

				
				categories.Add(new UberEats.Menu.Category
				{
					id = _uniqueNumberGenerator.Next().ToString(),
					title = new Title().CreateTitle(section.Title),
					entities = entities
				});

				#region MyRegion

				//foreach (var sectionMainMealItem in mealsBySection.Where(x => x.Key == "Whopper\u00AE"))
				//{

				//	uberMenu.items.Add(mainSectionItem);

				//	var variantModifierGroup = new Modifier_Groups
				//	{
				//		id = _uniqueNumberGenerator.Next,
				//		title = new Title { translations = new Dictionary<string, string>() { { "en-ZA", "Choose a Meal Type" } } },
				//		quantity_info = new Quantity_Info1()
				//		{
				//			quantity = new Quantity1()
				//			{
				//				min_permitted = 1,
				//				max_permitted = 1
				//			}
				//		}
				//	};

				//	uberMenu.modifier_groups.Add(variantModifierGroup);
				//	mainSectionItem.modifier_group_ids.ids.Add(variantModifierGroup.id);

				//	//Large, Medium, Alacarte
				//	foreach (var variant in sectionMainMealItem)
				//	{

				//		var variantItem = new UberEats.Menu.Item
				//		{
				//			id = variant.ProductId,
				//			title = new Title { translations = new Dictionary<string, string>() { { "en-ZA", variant.Title } } },
				//			price_info = new Price_Info { price = Convert.ToInt32(variant?.MainRelatedItem?.MainRelatedItem?.Price) }
				//		};

				//		//choose a meal type
				//		variantModifierGroup.modifier_options.Add(new Modifier_Options { id = variant.ProductId, type = EEntityType.ITEM.ToString() });



				//		//add modifiers for meal types i.e standard large drinks
				//		foreach (var modifierGroup in variant.RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
				//		{
				//			IEnumerable<RelatedProduct> modifierGroupItems = new List<RelatedProduct>();

				//			if (modifierGroup.Title == "Whopper")
				//			{
				//				foreach (var modifier in modifierGroup.RelatedProducts.FirstOrDefault().RelatedProducts)
				//				{
				//					modifierGroupItems = modifier.RelatedProducts;
				//					modifierGroup.Title = modifierGroupItems.FirstOrDefault().Title.Contains("Ketchup") ? "Whopper Build No" : "All Burger Build Extra";

				//					var modifierItemWhopperIds = new List<string>();

				//					//Pepsi Large, Fries etc
				//					foreach (var item in modifierGroupItems)
				//					{
				//						var id = _uniqueNumberGenerator.Next;

				//						uberMenu.items.Add(new UberEats.Menu.Item
				//						{
				//							id = id,
				//							title = CreateTitle(item.Title)
				//						});

				//						modifierItemWhopperIds.Add(id);
				//					}

				//					var modifierItemsWhopperGroup = new Modifier_Groups
				//					{
				//						id = _uniqueNumberGenerator.Next,
				//						title = new Title { translations = new Dictionary<string, string>() { { "en-ZA", modifierGroup.Title } } },
				//						quantity_info = new Quantity_Info1()
				//						{
				//							quantity = new Quantity1()
				//							{
				//								min_permitted = modifierGroup.IsMandatory ? 1 : 0,
				//								max_permitted = modifierGroup.Quantity
				//							}
				//						}
				//					};

				//					foreach (var modifierId in modifierItemWhopperIds)
				//					{
				//						modifierItemsWhopperGroup.modifier_options.Add(new Modifier_Options
				//						{
				//							id = modifierId,
				//							type = EEntityType.ITEM.ToString()
				//						});
				//					}
				//					uberMenu.modifier_groups.Add(modifierItemsWhopperGroup);
				//					variantItem.modifier_group_ids.ids.Add(modifierItemsWhopperGroup.id);

				//				}
				//			}
				//			else
				//			{
				//				modifierGroupItems = (modifierGroup.RelatedProducts.Any() && modifierGroup.RelatedProducts.First().RelatedProducts.Any()) ?
				//				modifierGroup.RelatedProducts.SelectMany(x => x.RelatedProducts) : modifierGroup.RelatedProducts;


				//				var modifierItemIds = new List<string>();

				//				//Pepsi Large, Fries etc
				//				foreach (var item in modifierGroupItems)
				//				{
				//					var id = _uniqueNumberGenerator.Next;

				//					uberMenu.items.Add(new UberEats.Menu.Item
				//					{
				//						id = id,
				//						title = CreateTitle(item.Title)
				//					});

				//					modifierItemIds.Add(id);
				//				}

				//				var modifierItemsGroup = new Modifier_Groups
				//				{
				//					id = _uniqueNumberGenerator.Next,
				//					title = new Title { translations = new Dictionary<string, string>() { { "en-ZA", modifierGroup.Title } } },
				//					quantity_info = new Quantity_Info1()
				//					{
				//						quantity = new Quantity1()
				//						{
				//							min_permitted = modifierGroup.IsMandatory ? 1 : 0,
				//							max_permitted = modifierGroup.Quantity
				//						}
				//					}
				//				};

				//				foreach (var modifierId in modifierItemIds)
				//				{
				//					modifierItemsGroup.modifier_options.Add(new Modifier_Options
				//					{
				//						id = modifierId,
				//						type = EEntityType.ITEM.ToString()
				//					});
				//				}

				//				uberMenu.modifier_groups.Add(modifierItemsGroup);
				//				variantItem.modifier_group_ids.ids.Add(modifierItemsGroup.id);
				//			}
				//		}

				//		uberMenu.items.Add(variantItem);
				//	}

				//	entities.Add(new UberEats.Menu.Entity
				//	{
				//		id = mainSectionItem.id,
				//		type = EEntityType.ITEM.ToString()
				//	});

				//	uberMenu.categories.Add(new UberEats.Menu.Category
				//	{
				//		id = _uniqueNumberGenerator.Next,
				//		title = new Title { translations = new Dictionary<string, string>() { { "en-ZA", section.Title } } },
				//		entities = entities
				//	});
				//} 
				#endregion
			}
			menu.category_ids.AddRange(categories.Select(x => x.id));
			uberMenu.categories.AddRange(categories);

			return uberMenu;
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

		private List<Item> DrinksVariantModifierItems(RelatedProduct variantGroup, List<Modifier_Groups> variantModifierGroups, List<Item> modifierItems)
		{
			var variantModifierItems = new List<Item>();
			var drinksModifierItems = new List<Item>();

			var items = variantGroup.RelatedProducts;

			var defaultProductPrice = items.Any(x => x.IsDefault)
				? items.First(x => x.IsDefault).Price
				: items.Count() == 1 && !items.Any(x => x.IsDefault)
				? items.FirstOrDefault().Price
				: 0;

			foreach (var item in items.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
			{
				variantModifierItems.Add(new Item
				{
					id = _uniqueNumberGenerator.Next().ToString(),
					title = new Title().CreateTitle(item.Title),
					price_info = new Price_Info()
					{
						price = (int)(item.Price - defaultProductPrice) * 100
					},
					external_data = item.ProductId
				});
			}

			if (items.Select(x => x.RelatedProducts).Any())
			{
				//Ice Options
				drinksModifierItems.Add(new Item
				{
					id = _uniqueNumberGenerator.Next().ToString(),
					title = new Title().CreateTitle(items.FirstOrDefault().RelatedProducts.FirstOrDefault().RelatedProducts.FirstOrDefault().Title),
					external_data = items.FirstOrDefault().RelatedProducts.FirstOrDefault().RelatedProducts.FirstOrDefault().ProductId
				});
			}

			modifierItems.AddRange(drinksModifierItems);

			variantModifierGroups.Add(CreateVariantModifierGroup(items.FirstOrDefault().RelatedProducts.FirstOrDefault(), drinksModifierItems));

			return variantModifierItems;
		}

		private List<Item> VariantModifierItems(RelatedProduct variantGroup)
		{
			var variantModifierItems = new List<Item>();

			var items = variantGroup.RelatedProducts.Any(x => x.RelatedProducts.Any()) 
				? variantGroup.RelatedProducts.SelectMany(x => x.RelatedProducts)
				:variantGroup.RelatedProducts;

			var defaultProductPrice = items.Any(x => x.IsDefault)
				? items.First(x => x.IsDefault).Price
				: items.Count() == 1 && !items.Any(x => x.IsDefault)
				? items.FirstOrDefault().Price
				: 0;
		
			foreach (var item in items)
			{
					variantModifierItems.Add(new Item
					{
						id = _uniqueNumberGenerator.Next().ToString(),
						title = new Title().CreateTitle(item.Title),
						price_info = new Price_Info()
						{
							price = (int)(item.Price - defaultProductPrice) * 100
						},
						external_data = item.ProductId
					});
			}
			return variantModifierItems;
		}

		private Variant CreateVariant(Product product, IGrouping<string, Product> mainMenuItem, string sectionTitle, Item mainItem)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();
			var variants = new List<string>
			{
				"Medium", "Large"
			};

			var noVariantsPrice = (product.Price - mainMenuItem.Select(x => x.Price).Min()) * 100;
			var sidesPrice = product.Price * 100;
			
			var item = new Item()
			{
				id = _uniqueNumberGenerator.Next().ToString(),
				title = new Title().CreateTitle(product.Title),
				price_info = new Price_Info()
				{
					price = product.IsMeal && variants.Any(product.Title.Contains) ? MinimumPrice(product, false, sectionTitle == "Sides", product.Title.Contains("Vegan Nuggets"))
					: !product.RelatedProducts.Any() ? (int)noVariantsPrice
					: sectionTitle == "Sides" && !product.IsMeal ? (int)sidesPrice
					: sectionTitle == "Sides" && product.Title.Contains("Small") ? GetPriceForChickenKing(product.RelatedProducts, mainItem)
					: sectionTitle == "Beverages" && product.RelatedProducts.Any() ? (int)noVariantsPrice
					: product.Title.Contains("Vegan Nuggets") && sectionTitle == "Veggie Kings" ? (int)noVariantsPrice
					: sectionTitle == "Kids Junior Meals" && product.Title.Contains("Nuggets") ? GetKidsNuggets(product, mainItem)
					: 0
				},
				external_data = product.ProductId
			};
			
			foreach(var relatedProduct in product.RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
			{
				if(relatedProduct.HasMainRelatedItem)
				{
					if (relatedProduct.Title.Contains("Drinks"))
					{	
						//Large Pepsi
						var items = DrinksVariantModifierItems(relatedProduct, variantModifierGroups, variantModifierItems);
						variantModifierItems.AddRange(items);
						//large drinks
						variantModifierGroups.Add(CreateVariantModifierGroup(relatedProduct, items));
						
					}
					else
					{
						foreach (var productGroup in relatedProduct.MainRelatedItem.RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
						{
							//Large chips
							var items = VariantModifierItems(productGroup);
							variantModifierItems.AddRange(items);
							//Large Sides
							variantModifierGroups.Add(CreateVariantModifierGroup(productGroup, items));
						}
					}
				}

				if (!relatedProduct.HasMainRelatedItem && relatedProduct.RelatedProducts.Any())
				{
					//Large chips, Large Pepsi
					var items = VariantModifierItems(relatedProduct);
					variantModifierItems.AddRange(items);
					//Large Sides, large drinks
					variantModifierGroups.Add(CreateVariantModifierGroup(relatedProduct, items));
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

		private IEnumerable<Variant> CreateVariants(IGrouping<string, Product> mainMenuItem, string sectionTitle, Item mainItem)
		{
			var variants = new List<Variant>();
			foreach (var variation in mainMenuItem)
			{
				variants.Add(CreateVariant(variation, mainMenuItem, sectionTitle, mainItem));
			}
			
			return variants;
		}

		private int GetPriceForChickenKing(RelatedProduct[] relatedProducts, Item mainMenuItem)
		{
			var mealPriceList = new List<double>();
			foreach(var product in relatedProducts)
			{
				mealPriceList.Add(product.RelatedProducts.FirstOrDefault().Price);
			}

			var mealPrice = (mealPriceList.Sum() * 100) - mainMenuItem.price_info.price;
			
			return (int)mealPrice;
		}

		private Modifier_Groups CreateVariantModifierGroup(RelatedProduct relatedProduct, List<Item> variantModifierItems)
		{
			return new Modifier_Groups()
			{
				id = _uniqueNumberGenerator.Next().ToString(),
				title = new Title { translations = new Dictionary<string, string>() { { "Title", relatedProduct.Title } } },
				quantity_info = new Quantity_Info1()
				{
					quantity = new Quantity1()
					{
						min_permitted = relatedProduct.IsMandatory ? 1 : 0,
						max_permitted = relatedProduct.Quantity == 0 ? relatedProduct.RelatedProducts.Count() : relatedProduct.Quantity,
					}
				},
				modifier_options = variantModifierItems.AsModifierOptions().ToList()
			};
		}

		private Func<string?, string> CreateImageUrl =>
			fileName => fileName is not null ? $"{_menuGenerationSettings.BaseImageUrl}/{fileName}" : String.Empty;


		private Func<IEnumerable<Product>, IEnumerable<string>, string?> FindMatchingFileName =>
		(products, fileNames) => fileNames
		.ToDictionary(x => x, y => y)
		.Concat(_menuGenerationSettings.ImageSynonyms)
		.FirstOrDefault(x => products.Any(y => x.Value.Contains(y.ProductId))).Value;

		private UberEats.Menu.Item CreateMeal(Func<IGrouping<string, Product>, UberEats.Menu.Item> createParentItem, IGrouping<string, Product> mealProducts)
		{
			UberEats.Menu.Item meal = createParentItem(mealProducts);

			LogWarningIfTrue(string.IsNullOrEmpty(meal.image_url), mealProducts);

			//meal.variants.AddRange(mealProducts.Select(x => CreateVariant(x, AddOptionToMenu)));

			return meal;
		}

		private UberEats.Menu.Item CreateItem(IGrouping<string, Product> products, IEnumerable<string> fileNames) =>
			new()
			{


				//image_url = fileNames.FirstOrDefault(),

				//id = products.OrderBy(x => x.ProductId).Select(x => x.ProductId).FirstOrDefault(),
				//title = new Title { translations = new Dictionary<string, string>() { { products.OrderBy(x => x.Title).Select(x => x.Title).FirstOrDefault(), ""} } },
				//description = new Description { translations = new Dictionary<string, string>() { { "Desc", "King Whopper" } } } ,
				image_url = fileNames.FirstOrDefault(),
				//price_info = new Price_Info { price = Convert.ToInt32(products.OrderBy(x => x.Price).Select(x => x.Price).FirstOrDefault()) } 
			};

		void LogWarningIfTrue(bool writeLog, IGrouping<string, Product> product)
		{
			if (writeLog)
			{
				_logger.LogWarning($"Condition not met for: {product.Key}");
				if (product.FirstOrDefault() is not null)
				{
					_logger.LogWarning($"ProductId:{product.FirstOrDefault()?.ProductId}");
					_logger.LogWarning($"ObjectNumber:{product.FirstOrDefault()?.ObjectNumber}");
				}
			}
		}

		private async Task<List<Service_Availability>> GetStoreAvailibility(string storeId)
		{
			var serviceAvailability = new UberEats.Menu.Menu().service_availability;

			var storesAvailability = await _service.GetStoresAvailability(OrderAggregator.UberEats);

			if (storesAvailability.IsFailure)
				return new List<Service_Availability>();

			var store = storesAvailability.Value.Where(x => x.StoreId.ToString() == storeId);
			var storeTradingDays = store.SelectMany(x => x.OpeningHours);
			var storeTradingHours = storeTradingDays.SelectMany(x => x.OpeningPeriods);

			foreach (var (day, hour) in storeTradingDays.Zip(storeTradingHours))
			{
				var availability = new Service_Availability
				{
					day_of_week = day.DayOfWeek.ToLower(),
					time_periods = new List<Time_Periods>
					{
						new Time_Periods { start_time = "00:00", end_time = "23:59" }
					}
				};
				serviceAvailability.Add(availability);
			}

			return serviceAvailability;
		}

		private void AddAllItems(Product product, ref UberEats.Menu.Item item, ref UberEatsMenu uberMenu, Product parent)
		{
			foreach (var related in product.RelatedProducts)
			{
				AddAllItems(related, ref item, ref uberMenu, product);
				var opts = new List<Modifier_Options>();
				if (IsModifierGroup(related))
				{
					item.modifier_group_ids.ids.Add(related.ProductId);

					if (!uberMenu.modifier_groups.Any(x => x.id == related.ProductId))
					{
						uberMenu.modifier_groups.Add(new Modifier_Groups
						{
							id = related.ProductId,
							title = new Title { translations = new Dictionary<string, string> { { "en_us", related.Title } } },
							modifier_options = related.RelatedProducts.Select(x => new Modifier_Options { id = x.ProductId }).ToList()
						});
					}
				}
			}
			if (!product.RelatedProducts.Any() && !product.Title.Contains("Build No"))//reached end of menu relations
			{
				//if (!uberMenu.items.Any(x => x.id == product.ProductId))
				//{
				//	uberMenu.items.Add(new UberEats.Menu.Item
				//	{
				//		id = product.ProductId,
				//		title = new Title { translations = new Dictionary<string, string> { { "en_us", product.Title } } },
				//		price_info = new Price_Info { price = (int)(product.Price * 100) },
				//		image_url = $"{_imageBaseUrl}/{product.ProductId}.jpg"
				//	});
				//}
			}
		}

		protected bool IsModifierGroup(Product product)
		{
			foreach (var prod in product.RelatedProducts)
			{
				if (prod.RelatedProducts.Any())
					return false;
			}
			return product.RelatedProducts.Any();
		}

		private bool IsItem(Product product)
		{
			foreach (var prod in product.RelatedProducts)
			{
				if (prod.RelatedProducts.Any())
					return false;
			}
			return product.RelatedProducts.Any();
		}

		private void AddUberSubModifiers(Product related, ref UberEats.Menu.Item item, ref UberEatsMenu uberMenu)
		{
			if (!uberMenu.modifier_groups.Any(x => x.id == related.ProductId))
			{
				uberMenu.modifier_groups.Add(new Modifier_Groups
				{
					id = related.ProductId,
					title = new Title
					{
						translations = new Dictionary<string, string> { { "en_us", related.Title } }
					}
				});
				return;
			}
			foreach (var product in related.RelatedProducts)
			{
				AddUberSubModifiers(product, ref item, ref uberMenu);
			}
			//if (!uberMenu.items.Any(x => x.id == related.ProductId))
			//	uberMenu.items.Add(new UberEats.Menu.Item
			//	{
			//		id = related.ProductId,
			//		title = new Title { translations = new Dictionary<string, string> { { "en_us", related.Title } } },
			//		price_info = new Price_Info { price = (int)(related.Price * 100) },
			//		image_url = $"{_imageBaseUrl}/{related.ProductId}.jpg"
			//	});

		
		}


		/// <summary>
		/// To calculate the minimum, I need the price of the protein, as well as the price of the default modifier
		/// </summary>
		/// <param name="product"></param>
		/// <returns></returns>
		private int MinimumPrice(Product product, bool isOneMeal, bool isSideMeal = false, bool isVeganNuggets = false)
		{
			var minimumModifierPrice = product?.RelatedProducts
									.Where(x => x.DisplayOrder != 0)
									.Where(y => y.RelatedProducts.Any())
									.Sum(y => y.RelatedProducts.Any(x => x.IsDefault) 
									? y.RelatedProducts.FirstOrDefault(x => x.IsDefault)?.Price 
									: y.RelatedProducts.FirstOrDefault()?.Price);

			var minimumSandwichPrice =
				product?.RelatedProducts.FirstOrDefault(x => x.DisplayOrder == 0)?.RelatedProducts.FirstOrDefault()?.Price;

			var minMealPrice = (minimumModifierPrice.GetValueOrDefault(0) + minimumSandwichPrice) * 100;
			var minModifierPrice = minimumModifierPrice.GetValueOrDefault(0) * 100;

			return isOneMeal || isSideMeal || isVeganNuggets ? (int)minMealPrice : (int)minModifierPrice;
		}

		private int GetKidsNuggets(Product product, Item mainItem)
		{
			var minimumModifierPrice = product?.RelatedProducts
									.Where(x => x.DisplayOrder != 0)
									.Where(y => y.RelatedProducts.Any())
									.Sum(y => y.RelatedProducts.Any(x => x.IsDefault)
									? y.RelatedProducts.FirstOrDefault(x => x.IsDefault)?.Price
									: y.RelatedProducts.FirstOrDefault()?.Price);

			var minimumSandwichPrice =
				product?.RelatedProducts.FirstOrDefault(x => x.DisplayOrder == 0)?.RelatedProducts.FirstOrDefault()?.Price;

			var mealPrice = (minimumModifierPrice.GetValueOrDefault(0) + minimumSandwichPrice) * 100;

			return (int)mealPrice - mainItem.price_info.price;
		}

		private int GetPriceForOneProduct(double price)
		{
			var productPrice = price * 100;
			return (int)productPrice;
		}
	}

	public class Variant 
	{
		public Item Item { get; set; }
		public List<Modifier_Groups> ModifierGroups { get; set; } = new();
		public List<Item> ModifierItems { get; set; } = new();
	}
}
