using System.Data;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using Newtonsoft.Json;
using Persistence;
using Persistence.Entities;
using PoS;
using PoS.OHEICS.Order;
using UberEats;
using UberEats.Menu;
using Utilities.Models;
using static Utilities.Enums;
using UberEatsStore = UberEats.Order;


namespace Utilities
{
	public class UberMenuGenerator : MenuBase
	{
		private readonly UberService _uberService;
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly OHEICSService _service;
		private readonly Repository _repository;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private readonly IFeatureManager _featureManager;
		private const OrderAggregator _aggregator = OrderAggregator.UberEats;
		private int menuItemId = 1;

		public UberMenuGenerator(ILogger<UberMenuGenerator> logger, OHEICSService service, TransactionService transactionService, UberService uberService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings, Repository repository, IFeatureManager featureManager) : base(logger, service, transactionService, menuGenerationSettings)
		{
			_uberService = uberService;
			_blobStorageClient = blobStorageClient;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = service;
			_logger = logger;
			_repository = repository;
			_featureManager = featureManager;
		}

		public async Task<List<MenuResponseModel>> CreateUberEatsMenu()
		{
			var oheicsUberStores = await _repository.GetStores();
			var uberStores = await _uberService.GetAllStores();

			//Generate menu only once per menu type i.e. Classic, Halaal etc.
			var generatedMenus = new List<(UberEatsMenu, string)>();
			foreach (var detail in _menuGenerationSettings.UberEats.MenuDetail)
			{
				//_logger.LogInformation("Generating Menu: ")
				generatedMenus.Add(await MenuGenerator(detail));
			}

			var allStoresHours = await _repository.Get<StoreHours>();

			var menuResponseList = await HandleMenuUpload(oheicsUberStores, uberStores, generatedMenus.ToList(), allStoresHours.Value);
			return menuResponseList;
		}

		public async Task<Result<string>> GetUberMenuJson()
		{
			var generatedMenus = new List<(UberEatsMenu, string)>();
			foreach (var detail in _menuGenerationSettings.UberEats.MenuDetail)
			{
				generatedMenus.Add(await MenuGenerator(detail));
			}

			return JsonConvert.SerializeObject(generatedMenus);
		}

		private async Task<List<MenuResponseModel>> HandleMenuUpload(List<OheicsStore> oheicsUberStores, Result<UberEatsStore.GetStoresResponse> uberStores, List<(UberEatsMenu, string)> menus, List<StoreHours> allStoresHours)
		{
			var menuResponseModelList = new List<MenuResponseModel>();
			//Use semaphore slim to not overload the uber eats endpoint with too many requests and try to optimize performance
			var semaphore = new SemaphoreSlim(10);

			//Cache menus
			var menuMappings = new Dictionary<string, UberEatsMenu>();

			//Classic, Halaal, Classic NoShakes, Halaal NoShakes
			if (menus.Count > 0) menuMappings[menus[0].Item2] = menus[0].Item1;
			if (menus.Count > 1) menuMappings[menus[1].Item2] = menus[1].Item1;
			if (menus.Count > 2) menuMappings[menus[2].Item2] = menus[2].Item1;
			if (menus.Count > 3) menuMappings[menus[3].Item2] = menus[3].Item1;
			if (menus.Count > 4) menuMappings[menus[4].Item2] = menus[4].Item1;
			if (menus.Count > 5) menuMappings[menus[5].Item2] = menus[5].Item1;
			if (menus.Count > 6) menuMappings[menus[6].Item2] = menus[6].Item1;
			if (menus.Count > 7) menuMappings[menus[7].Item2] = menus[7].Item1;


			//Loop through stores and upload menu per store
			await Task.WhenAll(uberStores.Value.stores
				.Join(
						oheicsUberStores,
						(uberStore) => uberStore.merchant_store_id,
						(oheicsUberStore) => oheicsUberStore.PartitionKey,
						(uberStore, oheicsUberStore) => new { uberStore, oheicsUberStore })
				.Select(async x =>
				{
					await semaphore.WaitAsync();

					var menuType = x.oheicsUberStore.NoShakes 

					? $"{x.oheicsUberStore.MenuType}_{x.oheicsUberStore.PricingGroup}_NoShakes"
					: $"{x.oheicsUberStore.MenuType}_{x.oheicsUberStore.PricingGroup}";
					try
					{
						if (menuMappings.TryGetValue(menuType, out var selectedMenu))
						{
							selectedMenu.menus.ForEach(y => y.service_availability = GetStoreAvailibility(x.uberStore.merchant_store_id, allStoresHours));
							await UploadUberMenu(x.uberStore, selectedMenu, menuResponseModelList, menuType);
						}
					}
					finally
					{
						semaphore.Release();
					}
				}));
			return menuResponseModelList;
		}


		public async Task<List<MenuResponseModel>> UploadUberMenu(UberEatsStore.Store uberStore, UberEatsMenu menu, List<MenuResponseModel> menuResponseModels, string menuType)
		{
			try
			{
				var uploadMenu = await _uberService.UploadMenu(menu, uberStore.store_id);

				//Log to console
				var logAction = uploadMenu.IsSuccess
						? new Action<string>(message =>
						{
							menuResponseModels.Add(new MenuResponseModel
							{
								Message = $"Uber Menu for {uberStore.name}: {uberStore.merchant_store_id} has been uploaded"
							});
							_logger.LogInformation(message);
						})
						: new Action<string>(message =>
						{
							menuResponseModels.Add(
							new MenuResponseModel
							{
								Error = uploadMenu.Error
							});
							_logger.LogError(uploadMenu.Error);
						});

				logAction($"Uber Menu for {uberStore.name}: {uberStore.merchant_store_id} has been uploaded");

			}
			catch (Exception ex)
			{
				_logger.LogError(ex, $"An error occurred while processing menu for {uberStore.name} with store id: {uberStore.merchant_store_id}");
			}
			return menuResponseModels;
		}

		public async Task<(UberEatsMenu, string)> MenuGenerator(UberMenuDetail menuDetail)
		{
			var menuItems = await MenuItems(menuDetail.StoreId,
											_aggregator,
											(p) =>
											{
												if (menuDetail.Exclusions.Any())
												{
													return !menuDetail.Exclusions.Any(exclusion => p.Title.Contains(exclusion, StringComparison.OrdinalIgnoreCase));
												}
												return true;
											});

			var availableImageFiles = await _blobStorageClient.FileNames(OrderAggregator.UberEats).ToListAsync();

			return (await PopulateUberEatsMenu(menuItems.Value, availableImageFiles, menuDetail.StoreId, menuDetail.MenuType), menuDetail.MenuType);
		}

		private async Task<UberEatsMenu> PopulateUberEatsMenu(IEnumerable<IGrouping<string, Product>> products, List<string> availableImageFiles, string storeId, string menuType)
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
				title = new Title { translations = new Dictionary<string, string> { { "en_us", $"{MenuName} - {menuType}" } } },
				id = "burgerKingMenu"
			};

			uberMenu.menus.Add(menu);
			var categories = new List<UberEats.Menu.Category>();
			var sections = menuType.Contains(Constants.ShakeBeverage)
				? _menuGenerationSettings.SectionMappings.Where(x => !x.Title.Contains(Constants.ShakeBeverage) && !Constants.HotBeveragesAndDessert.Any(x.Title.Contains))
				: _menuGenerationSettings.SectionMappings.Where(x => !Constants.HotBeveragesAndDessert.Any(x.Title.Contains));

			foreach (var section in sections)
			{
				//Remove OnlineAggregatorExclusions from sections item
				section.Items.RemoveAll(x => Constants.OnlineAggregatorExclusions.Any(x.Contains) || x.Contains(Constants.FamilyFeast));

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
					if (section.Title == Constants.UpcomingPromos)
					{
						if (await _featureManager.IsEnabledAsync(Constants.UpcomingPromos))
						{
							var alaCarteProduct = _menuGenerationSettings.AlaCartePromo?.Any(x => x.Key == sourceItem.Key && x.Value) == true;
							var largeMeal = _menuGenerationSettings.LargePromo?.Any(x => x.Key == sourceItem.Key && x.Value) == true;
							var product = alaCarteProduct || sourceItem.Count() == 1
												? sourceItem.FirstOrDefault(x => !x.Title.Contains(Constants.Medium) && !x.Title.Contains(Constants.Large))
												: largeMeal
												? sourceItem.FirstOrDefault(x => x.Title.Contains(Constants.Large))
												: sourceItem.FirstOrDefault(x => x.Title.Contains(Constants.Medium));

							product.IsPromo = true;
							product.IsAlacartePromoPricing = alaCarteProduct;
							product.IsLargePromoPricing = largeMeal;


							var promoItem = new Item
							{
								id = $"{product.Title} - Promo",
								title = product.Title.Contains(Constants.Medium) || sourceItem.Count() == 1 || product.Title.Contains(Constants.Large)
								? new Title().CreateTitle($"{product.Title}")
								: new Title().CreateTitle($"{product.MarketingDescription}"),
								description = new Description().CreateDescription(product.Description),
								image_url = CreateImageUrl(FindMatchingFileName(sourceItem, availableImageFiles)),
								external_data = $"{product.ProductId} - Promo",
								price_info = new Price_Info
								{
									price = (int)Math.Truncate(MainItemPricing(sourceItem, product.IsAlacartePromoPricing, product.IsLargePromoPricing))
								}
							};

							var variant = CreateVariant(product, promoItem);
							var modifierGroup = new Modifier_Groups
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
								modifier_options = new List<Modifier_Options>
								{
									new Modifier_Options
									{
										id = variant.Item.id,
										type = "ITEM"
									}
								}
							};
							promoItem.modifier_group_ids.ids.Add(modifierGroup.id);
							uberMenu.modifier_groups.Add(modifierGroup);
							uberMenu.modifier_groups.AddRange(variant.ModifierGroups);
							uberMenu.items.Add(promoItem);
							uberMenu.items.Add(variant.Item);
							uberMenu.items.AddRange(variant.ModifierItems);
							entities.Add(promoItem.AsEntity());
						}
					}
					else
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

		private Item CreateMainItem(IGrouping<string, Product> productGroup, IEnumerable<string> fileNames)
		{
			return new Item
			{
				id = productGroup.Key,
				title = new Title().CreateTitle(productGroup.Key),
				description = new Description().CreateDescription(productGroup.OrderBy(x => x.Description.Length).Last().Description),
				image_url = CreateImageUrl(FindMatchingFileName(productGroup, fileNames)),
				external_data = productGroup.Where(x => x.Title.Contains(Constants.Medium)).Select(x => x.ProductId).FirstOrDefault(),
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(MainItemPricing(productGroup, false, false))
				}
			};
		}

		public double MainItemPricing(IGrouping<string, Product> productGroup, bool isAlacartePromoPricing, bool isLargePromoPricing)
		{
			double price = 0;

			if (productGroup.Count() <= 2)
			{
				//sides
				if (productGroup.Where(x => !x.IsMeal).Count() > 0)
				{
					price = productGroup.Select(x => x.PriceInRandsAndCents).Min();
				}
				else
				{
					//meals no variants
					var defaultItems = productGroup.SelectMany(x => x.RelatedProducts).SelectMany(x => x.RelatedProducts).Where(x => x.IsDefault).Select(x => x.PriceInRandsAndCents);
					price = defaultItems.Sum();
				}
			}
			else
			{
				//meals with variants
				price = MainMealDefaultPrice(productGroup, isAlacartePromoPricing, isLargePromoPricing);
			}
			return price;
		}

		private static double MainMealDefaultPrice(IGrouping<string, Product> productGroup, bool isAlacartePromoPricing, bool isLargePromoPricing)
		{
			// Local function to encapsulate common selection logic
			double SelectDefaultPriceForTitle(string titleCriteria)
			{
				var product = productGroup.FirstOrDefault(x => x.Title.Contains(titleCriteria));
				return product?.RelatedProducts.SelectMany(rp => rp.RelatedProducts)
						   .Where(rp => rp.IsDefault)
						   .Sum(rp => rp.PriceInRandsAndCents) ?? 0;
			}

			// Check for Six Piece Side and return the corresponding price
			if (Constants.SixPieceSides.Any(productGroup.Key.Contains))
			{
				return SelectDefaultPriceForTitle(Constants.SixPieceMedium);
			}

			// Check for Nine Piece Side and return the corresponding price
			if (productGroup.Key.Contains(Constants.NinePieceSide))
			{
				return SelectDefaultPriceForTitle(Constants.NinePieceMedium);
			}

			// Check for Medium products with related products
			if (productGroup.SelectMany(x => x.RelatedProducts).Any())
			{
				if (isAlacartePromoPricing)
					return productGroup.First().PriceInRandsAndCents;
				else if (isLargePromoPricing)
					return SelectDefaultPriceForTitle(Constants.Large);
				else
					return SelectDefaultPriceForTitle(Constants.Medium);
			}

			// Check for Medium products without related products
			if (productGroup.Any(x => x.Title.Contains(Constants.Medium)))
			{
				return productGroup.First(x => x.Title.Contains(Constants.Medium)).PriceInRandsAndCents;
			}

			// Default return when none of the above conditions are met
			return productGroup.FirstOrDefault()?.PriceInRandsAndCents ?? 0;
		}

		public double VariantPricing(Product product, Item mainMeal)
		{
			double price = 0;
			var aLaCarte = product.Price != 0 && !Constants.Exclusions.Any(product.Title.Contains);
			var meal =
				product.RelatedProducts.SelectMany(x => x.RelatedProducts).Any() && product.MainRelatedItem is not null ?
				product.RelatedProducts.SelectMany(x => x.RelatedProducts).Where(x => x.IsDefault).Concat(product.MainRelatedItem.RelatedProducts.Where(x => !x.IsDefault))
				: null;

			var truncatedPrice = (int)Math.Truncate(product.PriceInRandsAndCents);

			price = product.MealNoVariants || product.IsFamilyMeal ? 0
				: aLaCarte ? product.PriceInRandsAndCents - mainMeal.price_info.price
				: meal is null ? Math.Round((double)truncatedPrice - mainMeal.price_info.price, 0)
				: meal.Sum(x => x.PriceInRandsAndCents) - mainMeal.price_info.price;

			return Math.Round(price, 0, MidpointRounding.AwayFromZero);
		}

		private IEnumerable<Variant> CreateVariants(IGrouping<string, Product> mainMenuItem, Item meal)
		{
			var variants = new List<Variant>();
			foreach (var variation in mainMenuItem.OrderBy(x => x.DisplayOrder))
			{
				variants.Add(CreateVariant(variation, meal));
			}

			return variants;
		}

		private Variant CreateVariant(Product product, Item meal)
		{
			var variantModifierGroups = new List<Modifier_Groups>();
			var variantModifierItems = new List<Item>();

			var item = new Item()
			{
				id = product.IsPromo ? $"{product.Title}-{product.ProductId} - Promo" : $"{product.Title}-{product.ProductId}",
				title = new Title().CreateTitle(product.Title),
				external_data = product.RelatedProducts.Where(x => x.DisplayOrder == 0).Any(x => x.RelatedProducts.Any()) ?
				$"{product.ProductId}-{product.RelatedProducts.Where(x => x.DisplayOrder == 0).FirstOrDefault().RelatedProducts.FirstOrDefault().ProductId}"
				: product.ProductId,
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(VariantPricing(product, meal))
				}
			};

			foreach (var relatedProduct in product.RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
			{

				if (relatedProduct.HasMainRelatedItem)
				{

					if (product.IsFamilyMeal)
					{
						//Burgers for King Size combos
						var mainItems = VariantModifierItems(relatedProduct, product.Title, false);
						variantModifierItems.AddRange(mainItems);
						variantModifierGroups.Add(CreateVariantModifierGroup(relatedProduct, mainItems, product.Title));

						//Burger modifiers
						foreach (var mainItem in relatedProduct.RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
						{
							foreach (var modifier in mainItem.RelatedProducts)
							{
								var items = VariantModifierItems(modifier, product.Title, false);
								variantModifierItems.AddRange(items);
								variantModifierGroups.Add(CreateVariantModifierGroup(modifier, items, product.Title));

								mainItems.Where(x => x.title.translations.FirstOrDefault().Value == mainItem.Title).Select(x => x.modifier_group_ids.ids).FirstOrDefault()
									.Add(variantModifierGroups.Where(x => x.title.translations.FirstOrDefault().Value == modifier.MarketingDescription)
									.Select(x => x.id).FirstOrDefault());
							}

						}
					}
					else
					{
						foreach (var modifier in relatedProduct.MainRelatedItem.RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
						{
							//Burger modifiers
							var items = VariantModifierItems(modifier, product.Title, product.IsPromo);
							variantModifierItems.AddRange(items);
							variantModifierGroups.Add(CreateVariantModifierGroup(modifier, items, product.Title));
						}
					}

				}

				if (!relatedProduct.HasMainRelatedItem && relatedProduct.RelatedProducts.Any() && !Constants.MainItems.Any(relatedProduct.RelatedProducts[0].Title.ToLower().Contains))
				{
					//Large chips, Large Pepsi
					var items = VariantModifierItems(relatedProduct, product.Title, product.IsPromo);
					variantModifierItems.AddRange(items);
					//Large Sides, large drinks
					variantModifierGroups.Add(CreateVariantModifierGroup(relatedProduct, items, product.Title));
				}
			}

			if (product.IsFamilyMeal)
			{
				item.modifier_group_ids.ids.AddRange(variantModifierGroups.Where(x => x.modifier_options.Count() <= 3 && x.quantity_info.quantity.max_permitted == 1).Select(x => x.id));
			}
			else
			{
				item.modifier_group_ids.ids.AddRange(variantModifierGroups.Select(x => x.id));
			}

			return new Variant()
			{
				Item = item,
				ModifierGroups = variantModifierGroups,
				ModifierItems = variantModifierItems
			};

		}

		private List<Item> VariantModifierItems(RelatedProduct variantGroup, string productTitle, bool isPromo)
		{
			var variantModifierItems = new List<Item>();

			var items =
				isPromo && variantGroup.Title.Contains(Constants.BuildNo)
				? variantGroup.RelatedProducts.Where(x => x.IsSaleable)
				: isPromo
				? GetPromoModifiers(variantGroup)
				: variantGroup.RelatedProducts.Any(x => x.RelatedProducts.Any()) && !variantGroup.GourmetSandwich
				? variantGroup.RelatedProducts.SelectMany(x => x.RelatedProducts).Where(x => x.IsSaleable)
				: variantGroup.RelatedProducts.Where(x => x.IsSaleable);

			var defaultPrice = items.Where(x => x.IsDefault).Select(x => x.PriceInRandsAndCents).FirstOrDefault();

			foreach (var item in items)
			{
				var price = item.PriceInRandsAndCents;
				var id = $"{productTitle} - {item.Title} - {menuItemId++}";
				variantModifierItems.Add(new Item
				{
					id = id.Length < 255 ? id : id.Substring(0, 255),
					title = new Title().CreateTitle(item.Title),
					external_data = item.ProductId,
					price_info = new Price_Info
					{
						price = item.IsDefault || price - defaultPrice < 0
						? 0
						: (int)Math.Round(price - defaultPrice)
					}
				});
			}
			return variantModifierItems;
		}

		private static IEnumerable<RelatedProduct> GetPromoModifiers(RelatedProduct variantGroup)
		{
			var defaultItem = variantGroup.RelatedProducts.FirstOrDefault(x => x.IsDefault) is not null ?
				variantGroup.RelatedProducts.FirstOrDefault(x => x.IsDefault)
				: new RelatedProduct();

			return variantGroup.RelatedProducts.Where(x => (x.IsDefault && x.IsSaleable)
			|| (x.IsMandatory && Constants.JrPromoInclusions.Any(x.Title.Contains))
			|| (x.IsMandatory && x.Price - defaultItem?.Price == 0));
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

		private Modifier_Groups CreateVariantModifierGroup(RelatedProduct relatedProduct, List<Item> variantModifierItems, string productTitle)
		{
			var id = $"{productTitle} - {relatedProduct.Title} - {menuItemId++}";
			return new Modifier_Groups()
			{
				id = id.Length < 255 ? id : id.Substring(0, 255),
				title = new Title { translations = new Dictionary<string, string>() { { "Title", relatedProduct.MarketingDescription } } },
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

		private List<Service_Availability> GetStoreAvailibility(string storeId, List<StoreHours> allStoresHours)
		{

			var serviceAvailability = new UberEats.Menu.Menu().service_availability;
			var storeHours = allStoresHours.FirstOrDefault(x => x.RowKey == storeId);

			foreach (var storeHoursData in storeHours.StoreHoursData)
			{
				var availability = new Service_Availability
				{
					day_of_week = storeHoursData.Key.ToLower(),
					time_periods = new List<Time_Periods>
					{
						new Time_Periods { start_time = storeHoursData.Value.Split("-")[0], end_time = storeHoursData.Value.Split("-")[1] }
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
