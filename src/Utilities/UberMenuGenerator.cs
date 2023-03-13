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
		private readonly UberService _uberService;
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly OHEICSService _service;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();

		public UberMenuGenerator(ILogger<UberMenuGenerator> logger, OHEICSService service, UberService uberService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, service)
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
					var mainItem = CreateMainItem(sourceItem, availableImageFiles);

					//Large, medium, A la carte
					var variants = CreateVariants(sourceItem, mainItem);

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

			ApplyPricing(uberMenu, products);

			return uberMenu;
		}

		private void ApplyPricing(UberEatsMenu? uberMenu, IEnumerable<IGrouping<string, Product>> products)
		{
			ApplyPricingForMainItems(uberMenu, products);
			ApplyPricingForVariants(uberMenu, products);
			ApplyPricingForVariantModifierItems(uberMenu, products);
		}

		private void ApplyPricingForMainItems(UberEatsMenu? uberMenu, IEnumerable<IGrouping<string, Product>> products)
		{

			var itemsInCategories = uberMenu.categories.SelectMany(x => x.entities).Select(x => x.id);
			var mainItems = uberMenu.items.Where(x => itemsInCategories.Contains(x.id));

			foreach(var item in mainItems)
			{
				var oheicsMenuItem = products.FirstOrDefault(x => x.Key == item.title.translations.FirstOrDefault().Value);
				double price = 0;

				try
				{
					if (oheicsMenuItem.Count() <= 2)
					{
						//sides
						if (oheicsMenuItem.Where(x => !x.IsMeal).Count() > 0)
						{
							price = oheicsMenuItem.Select(x => x.Price).Min() * 100;
						}
						else
						{
							//Meals no variants
							var mealsNoVariants = oheicsMenuItem.SelectMany(x => x.RelatedProducts).SelectMany(x => x.RelatedProducts).Where(x => x.IsDefault)
								.Concat(oheicsMenuItem.FirstOrDefault().MainRelatedItem.RelatedProducts);
							var mealPrice = mealsNoVariants.Sum(x => x.Price) * 100;
							price = Math.Truncate(mealPrice);
						}
					}
					else
					{
						
						//Meals with variants
						var mealsWithVariants = oheicsMenuItem.Where(x => x.Price != 0).Select(x => x.Price).Min() * 100;
						price = Math.Truncate(mealsWithVariants);
					}
				}
				catch(Exception ex)
				{
					_logger.LogError($"{item}");
				}

				item.price_info = new Price_Info
				{
					price = (int)price
				};
			}
		}

		private void ApplyPricingForVariants(UberEatsMenu? uberMenu, IEnumerable<IGrouping<string, Product>> products)
		{
			var sizes = new List<string>
			{
				"Medium",
				"Large"
			};
			var beverages = uberMenu.categories.Where(x => x.title.translations.FirstOrDefault().Value == "Beverages").Select(x => x.entities.Select(x => x.id));
			
			foreach (var product in products)
			{	
				var variants = uberMenu.items.Where(x => product.Select(y => y.ProductId).Contains(x.external_data));
				var variantIds = variants.Select(x => x.id);
				
				foreach(var variant in variants.Where(x => string.IsNullOrEmpty(x.image_url)))
				{
					var oheicsItem = product.Where(x => x.ProductId == variant.external_data);
					var isAlLaCarte = oheicsItem.FirstOrDefault().Price != 0 && !sizes.Any(oheicsItem.FirstOrDefault().Title.Contains);
					var itemPrices = isAlLaCarte ? oheicsItem
						: oheicsItem.FirstOrDefault().RelatedProducts.Any(x => x.RelatedProducts.Any()) && !beverages.FirstOrDefault().Any(x => variantIds.Any(y => y == x))
						? oheicsItem.FirstOrDefault()?.RelatedProducts.SelectMany(x => x?.RelatedProducts.Where(x => x.IsDefault)).Concat(oheicsItem.FirstOrDefault()?.MainRelatedItem?.RelatedProducts.Where(x => !x.IsDefault))
						: oheicsItem;
					var mealPrice = itemPrices.Sum(x => x.Price) * 100;

					variant.price_info = new Price_Info
					{
						price = isAlLaCarte ? 0 : (int)Math.Truncate(mealPrice) - variants.Where(x => !string.IsNullOrEmpty(x.image_url)).Select(x => x.price_info.price).FirstOrDefault()
					};
				}
			}
		}

		private void ApplyPricingForVariantModifierItems(UberEatsMenu? uberMenu, IEnumerable<IGrouping<string, Product>> products)
		{

			foreach (var product in products)
			{
				var variants = uberMenu.items.Where(x => product.Select(y => y.ProductId).Contains(x.external_data));

				foreach(var variant in variants.Where(x => string.IsNullOrEmpty(x.image_url)))
				{
					foreach(var id in variant.modifier_group_ids.ids)
					{
						var variantModifierGroups = uberMenu.modifier_groups.Where(x => x.id == id);
						var modifierGroup = product.SelectMany(x => x.RelatedProducts.Where(x => x.Title == variantModifierGroups.FirstOrDefault().title.translations.FirstOrDefault().Value)).Any()
							? product.SelectMany(x => x.RelatedProducts.Where(x => x.Title == variantModifierGroups.FirstOrDefault().title.translations.FirstOrDefault().Value))
							: product.SelectMany(x => x.RelatedProducts).SelectMany(x => x.RelatedProducts).SelectMany(x => x.RelatedProducts).Where(x => x.Title == variantModifierGroups.FirstOrDefault().title.translations.FirstOrDefault().Value);
						
						foreach(var modifiers in variantModifierGroups.Select(x => x.modifier_options))
						{
							var modifierItems = uberMenu.items.Where(x => modifiers.Select(y => y.id).Any(x.id.Contains));

							VariantModifierItem(modifierGroup.FirstOrDefault(), modifierItems);
						}

					}
				}
			}
		}

		private Item CreateMainItem(IGrouping<string, Product> productGroup, IEnumerable<string> fileNames)
		{
			return new Item
			{
				id = _uniqueNumberGenerator.Next().ToString(),
				title = new Title().CreateTitle(productGroup.Key),
				description = new Description().CreateDescription(productGroup.OrderBy(x => x.Description.Length).Last().Description),
				image_url = CreateImageUrl(FindMatchingFileName(productGroup, fileNames)),
				price_info = new Price_Info()
				{
					//price = GetPriceForMainItem(productGroup)
				},
				external_data = productGroup.Select(x => x.ProductId).FirstOrDefault()
			};
		}

		private int GetPriceForMainItem(IGrouping<string, Product> productGroup)
		{
			var alLaCartePrice = productGroup.Where(x => !x.IsMeal).Any() ? productGroup?.Where(x => !x.IsMeal).Select(x => x.Price).Min() * 100 : 0;

			var groupedItems = _menuGenerationSettings.UberEats.MenuDetail.SelectMany(x => x.GroupedItems);

			return groupedItems.Any(productGroup.Key.Contains) ? 0
				: productGroup.Count() <= 2 ? productGroup.Where(x => x.IsMeal).Select(x => MinimumPrice(x))
				.Concat(productGroup.Where(x => !x.IsMeal).Select(x => GetPriceForOneProduct(x.Price)))
				.Min()
				: (int)alLaCartePrice;
		}

		private IEnumerable<Variant> CreateVariants(IGrouping<string, Product> mainMenuItem, Item mainItem)
		{
			var variants = new List<Variant>();
			foreach (var variation in mainMenuItem)
			{
				variants.Add(CreateVariant(variation, mainMenuItem, mainItem));
			}

			return variants;
		}

		private Variant CreateVariant(Product product, IGrouping<string, Product> mainMenuItem, Item mainItem)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();

			var item = new Item()
			{
				id = _uniqueNumberGenerator.Next().ToString(),
				title = new Title().CreateTitle(product.Title),
				price_info = new Price_Info()
				{
					//price = GetPriceForVariant(product, mainMenuItem, mainItem)
				},
				external_data = product.ProductId
			};

			foreach (var relatedProduct in product.RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
			{
				if (relatedProduct.HasMainRelatedItem)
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

		private int GetPriceForVariant(Product product, IGrouping<string, Product> mainMenuItem, Item mainItem)
		{
			var noVariantsPrice = (product.Price - mainMenuItem.Select(x => x.Price).Min()) * 100;
			var sidesPrice = product.Price * 100;
			var mealsNoVariants = _menuGenerationSettings.UberEats.MenuDetail.SelectMany(x => x.MealsNoVariants);
			var sidesPriceException = _menuGenerationSettings.UberEats.MenuDetail.SelectMany(x => x.SidesPriceException);

			return product.IsMeal && !product.Title.Contains("Small") && !mealsNoVariants.Any(product.Title.Contains) ? MinimumPrice(product)
				: Math.Truncate(product.Price * 100) == mainItem.price_info.price ? 0
				: sidesPriceException.Any(product.Title.Contains) ? GetSidesPriceException(product, mainItem, sidesPrice)
				: (int)noVariantsPrice;
		}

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
						//price = (int)(item.Price - defaultProductPrice) * 100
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
				: variantGroup.RelatedProducts;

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
						//price = (int)(item.Price - defaultProductPrice) * 100
					},
					external_data = item.ProductId
				});
			}
			return variantModifierItems;
		}

		private void VariantModifierItem(RelatedProduct variantGroup, IEnumerable<Item> modifierItems)
		{
			if (variantGroup != null)
			{
				var items = variantGroup.RelatedProducts.Any(x => x.RelatedProducts.Any()) && !variantGroup.Title.Contains("Drinks")
					? variantGroup.RelatedProducts.SelectMany(x => x.RelatedProducts)
					: variantGroup.RelatedProducts;

				var defaultProductPrice = items.Any(x => x.IsDefault)
					? items.First(x => x.IsDefault).Price
					: items.Count() == 1 && !items.Any(x => x.IsDefault)
					? items.FirstOrDefault().Price
					: 0;


				foreach (var modifierItem in modifierItems)
				{
					var price = (items.Where(x => x.ProductId == modifierItem.external_data).FirstOrDefault().Price - defaultProductPrice) * 100;
					modifierItem.price_info = new Price_Info
					{
						price = (int)price
					};
				}
			}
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

		private int MinimumPrice(Product product)
		{
			var groupedItems = _menuGenerationSettings.UberEats.MenuDetail.SelectMany(x => x.GroupedItems);
			var mealsNoVariants = _menuGenerationSettings.UberEats.MenuDetail.SelectMany(x => x.MealsNoVariants);

			var minimumModifierPrice = product?.RelatedProducts
									.Where(x => x.DisplayOrder != 0)
									.Where(y => y.RelatedProducts.Any())
									.Sum(y => y.RelatedProducts.Any(x => x.IsDefault)
									? y.RelatedProducts.FirstOrDefault(x => x.IsDefault)?.Price
									: y.RelatedProducts.FirstOrDefault()?.Price);

			var minimumSandwichPrice =
				product?.RelatedProducts.FirstOrDefault(x => x.DisplayOrder == 0)?.RelatedProducts.FirstOrDefault()?.Price;

			var mealPrice = (minimumModifierPrice.GetValueOrDefault(0) + minimumSandwichPrice) * 100;
			var lowestModifierPrice = minimumModifierPrice.GetValueOrDefault(0) * 100;

			return groupedItems.Any(product.Title.Contains) || mealsNoVariants.Any(product.Title.Contains) ? (int)mealPrice : (int)lowestModifierPrice;
		}

		private int GetPriceForOneProduct(double price)
		{
			var productPrice = price * 100;
			return (int)productPrice;
		}

		private int GetSidesPriceException(Product product, Item mainMenuItem, double sidesPrice)
		{
			var mealPriceList = new List<double>();
			var groupedItems = _menuGenerationSettings.UberEats.MenuDetail.SelectMany(x => x.GroupedItems);
			
			if (groupedItems.Any(product.Title.Contains))
			{
				return (int)sidesPrice;
			}
			else
			{
				foreach (var relatedProduct in product.RelatedProducts)
				{
					mealPriceList.Add(relatedProduct.RelatedProducts.FirstOrDefault().Price);
				}

				var mealPrice = (mealPriceList.Sum() * 100) - mainMenuItem.price_info.price;

				return (int)mealPrice;
			}
		}

		private Func<string?, string> CreateImageUrl =>
			fileName => fileName is not null ? $"{_menuGenerationSettings.BaseImageUrl}/{fileName}" : String.Empty;

		private Func<IEnumerable<Product>, IEnumerable<string>, string?> FindMatchingFileName =>
		(products, fileNames) => fileNames
		.ToDictionary(x => x, y => y)
		.Concat(_menuGenerationSettings.ImageSynonyms)
		.FirstOrDefault(x => products.Any(y => x.Value.Contains(y.ProductId))).Value;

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

	}

	public class Variant 
	{
		public Item Item { get; set; }
		public List<Modifier_Groups> ModifierGroups { get; set; } = new();
		public List<Item> ModifierItems { get; set; } = new();
	}
}
