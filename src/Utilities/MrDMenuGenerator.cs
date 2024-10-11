using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MrD;
using MrD.Menu;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using PoS;
using PoS.OHEICS.Order;
using Utilities.Models;

namespace Utilities
{

	public class MrDMenuGenerator : MenuBase
	{
		private readonly ILogger<MrDMenuGenerator> _logger;
		private readonly MrDRSSPService _mrdService;
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly UniqueId _uniqueNumberGenerator = new();

		private bool ignoreShakes = false;

		public MrDMenuGenerator(ILogger<MrDMenuGenerator> logger, OHEICSService service, TransactionService transactionService, MrDRSSPService mrdService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, service, transactionService, menuGenerationSettings)
		{
			_logger = logger;
			_mrdService = mrdService;
			_blobStorageClient = blobStorageClient;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		public async Task<List<MenuResponseModel>> UpdateMrDMenus()
		{
			var menuResponseList = new List<MenuResponseModel>();
			var menuTypeGenerations = _menuGenerationSettings.MrD.MenuDetail
				.Select(async menuType =>
				{
					ignoreShakes = menuType.Exlusions.Any(x => x == "Shake");
					var menu = await GenerateMrDMenu(menuType, OrderAggregator.MrD);
					var result = await UploadMenu(menu.Value, menuResponseList);
				});

			foreach (var task in menuTypeGenerations)
			{
				await task.ConfigureAwait(false);
			}
			return menuResponseList;
		}

		public async Task<Result<string>> GetMrDMenuJson()
		{
			var menuList = new List<MrDMenu>();
			var menuTypeGenerations = _menuGenerationSettings.MrD.MenuDetail
				.Select(async menuType =>
				{
					var menu = await GenerateMrDMenu(menuType, OrderAggregator.MrD);
					menuList.Add(menu.Value);
				});

			foreach (var task in menuTypeGenerations)
			{
				await task.ConfigureAwait(false);
			}

			return JsonConvert.SerializeObject(menuList);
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
				_logger.LogInformation($"MrD Menu type: {menu.menu_type} id:{menuResult.Value} NoShakes:{ignoreShakes} uploaded");
			}
			return (menuResult, menuResponseList);
		}

		private async Task<Result<MrDMenu>> GenerateMrDMenu(MenuDetail menuDetail, OrderAggregator orderAggregator)
		{
			var menuItems = await MenuItems(menuDetail.StoreId,
											orderAggregator,
											(p) => { 
												if(menuDetail.Exlusions.Any())
												{
													return !menuDetail.Exlusions.Any(x => p.Title.Contains(x, StringComparison.InvariantCultureIgnoreCase));
												}
												 return true;
											});

			var availableFiles = await _blobStorageClient.FileNames(OrderAggregator.MrD).ToListAsync();

			return GetMrDMenu(menuItems.Value, availableFiles,menuDetail.MenuType);
		}

		public async Task WriteOHEICSMenu(string storeId, OrderAggregator orderAggregator)
		{
			var menu = await _service.GetMenu(storeId, orderAggregator).ConfigureAwait(false);

			using var writer = System.IO.File.CreateText("oheicsmenu.json");
			//var test = menu.Value.Categories[1].Categories[2];
			//foreach (var product in test.Products)
			//{
			//	if (product.Title.Contains("Hot"))
			//	{
			//		var test2 = product.MainRelatedItem.RelatedProducts[0];
			//		var test3 = product.MainRelatedItem.RelatedProducts[0].RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable);
			//	}
			//}
			await writer.WriteAsync(JsonConvert.SerializeObject(menu.Value)).ConfigureAwait(false);
		}

		/// <summary>
		/// To calculate the minimum, I need the price of the protein, as well as the price of the default modifier
		/// </summary>
		/// <param name="product"></param>
		/// <returns></returns>
		private float MinimumPrice(Product product)
		{
			var minimumModifierPrice = product.RelatedProducts
									.Where(x => x.DisplayOrder != 0)
									.Where(y => y.RelatedProducts.Any())
									.Sum(y => (y.RelatedProducts.Length > 0) ? y.RelatedProducts.FirstOrDefault(x => x.IsDefault)?.Price : y.RelatedProducts.FirstOrDefault()?.Price);

			var minimumSandwichPrice =
				product.RelatedProducts.First(x => x.DisplayOrder == 0).RelatedProducts.First().Price;

			return (float)(minimumModifierPrice.GetValueOrDefault(0) + minimumSandwichPrice);
		}

		private Func<IEnumerable<Product>, IEnumerable<string>, string?> FindMatchingFileName =>
			(products, fileNames) => fileNames
				.ToDictionary(x => x, y => y)
				.Concat(_menuGenerationSettings.ImageSynonyms)
				.FirstOrDefault(x => products.Any(y => x.Key.Contains(y.ProductId))).Value;

		private Func<string?, string> CreateImageUrl =>
			fileName => fileName is not null ? $"{_menuGenerationSettings.BaseImageUrl}/{fileName}" : String.Empty;

		MrD.Menu.Variant CreateVariant(Product product, Action<Option> AddOptionToMenu)
		{
			var variant = new MrD.Menu.Variant()
			{
				id = _uniqueNumberGenerator.Next(),
				name = product.Title,
				price = (float)product.Price,
				sku = product.ProductId,
				visible = product.IsVisible
			};

			if (product.IsMeal)
			{
				variant.sku = product.IsMeal && !product.IsFamilyMeal ? $"{product.ProductId}-{product.RelatedProducts.First(x => x.DisplayOrder == 0).RelatedProducts[0].ProductId}" :
					product.ProductId;
				variant.price = MinimumPrice(product);
			}

			if (product.HasMainRelatedItem && !product.IsFamilyMeal)
			{ 
				var mainItemOptions = MainItemOptions(product.MainRelatedItem.RelatedProducts[0], product.IsFamilyMeal);
				//if (product.Title.Contains("Hot"))
				//{
				//	try
				//	{
				//		var settings = new JsonSerializerSettings
				//		{
				//			Error = (sender, args) =>
				//			{
				//				// Log the serialization error
				//				Console.WriteLine(args.ErrorContext.Error.Message);
				//				args.ErrorContext.Handled = true;
				//			},
				//			ReferenceLoopHandling = ReferenceLoopHandling.Error,
				//			Converters = new List<JsonConverter>()
				//		};

				//		var test = JsonConvert.SerializeObject(product.MainRelatedItem.RelatedProducts.ToList(), settings);
				//	}
				//	catch (JsonSerializationException sx)
				//	{
				//		_logger.LogError(sx.Message);
				//	}
				//	catch (Exception ex)
				//	{
				//		_logger.LogError(ex.Message);
				//	}
				//}
				mainItemOptions.ForEach(option => AddOptionToMenu(option));
				variant.options.AddRange(mainItemOptions.Select(x => new OptionReference(x)));
			}

			if (product.OtherRelatedItems.Any())
			{
				var options = new List<List<Option>>();

				if (product.IsFamilyMeal)
				{
					options = product.OtherRelatedItems.Where(x => !x.HasMainRelatedItem).OrderBy(x => x.DisplayOrder).Select(x => CreateOption(x)).ToList();
				}
				else
				{
					options = product.OtherRelatedItems.OrderBy(x => x.DisplayOrder).Select(x => CreateOption(x)).ToList();
				}

				foreach (var option in options)
				{
					variant.options.AddRange(option.Select(x => new OptionReference(x)));
					option.ForEach(opt => AddOptionToMenu(opt));
				}
			}

			return variant;
		}

		private Addon CreateAddOnGroup(string name, int displayOrder)
		{
			return new Addon
			{
				name = name,
				minimum_select = 1,
				maximum_select = 1,
				sku = "No Sku",
				id = _uniqueNumberGenerator.Next(),
				label = displayOrder == Constants.DisplayOrderKingSizeComboNuggets ? $"Nuggets" : $"Choose your burger - {name}",
				items = new List<AddonItem>(),
				price_modifier = "0" 
			};
		}

		private Item CreateMeal(Func<IGrouping<string, Product>, Item> createParentItem, Action<Option> AddOptionToMenu, IGrouping<string, Product> mealProducts)
		{
			Item meal = createParentItem(mealProducts);

			LogWarningIfTrue(string.IsNullOrEmpty(meal.image_url), mealProducts);

			meal.variants.AddRange(mealProducts.OrderBy(x=>x.DisplayOrder).Select(x => CreateVariant(x, AddOptionToMenu)));

			return meal;
		}

		private MrDMenu GetMrDMenu(IEnumerable<IGrouping<string, Product>> products, List<string> fileNames, string menuType)
		{
			var mrdMenu = new MrDMenu
			{
				name = $"{MenuName} - {menuType}",
				menu_type = menuType
			};

			foreach (var section in _menuGenerationSettings.SectionMappings.Where(x => x.Items.Any() && (ignoreShakes ? !Constants.HotBeveragesAndDessert.Any(x.Title.Contains) && !Constants.ShakeBeverage.Contains(x.Title) : !Constants.HotBeveragesAndDessert.Any(x.Title.Contains))
			&& !x.Title.Contains(Constants.UpcomingPromos)))
			{
				var menuSection = new Section() { name = section.Title, sku = _uniqueNumberGenerator.Next().ToString() };

				//Remove OnlineAggregatorExclusions from sections items
				section.Items.RemoveAll(x => Constants.OnlineAggregatorExclusions.Any(x.Contains) || x.Contains(Constants.FamilyFeast));

				menuSection.items.AddRange(section.Items.Join(products,
															(item) => item,
															(product) => product.Key,
															(section, productGroup) => CreateMeal((p) => CreateItem(p, fileNames), (m) => mrdMenu.options.Add(m), productGroup)));

				if (menuSection.items.Any())
				{
					mrdMenu.sections.Add(menuSection);
					mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}
			}

			var addOnSection = CreateAddOnSection();
			mrdMenu.sections.Add(PopulateItemForAddOn(addOnSection, mrdMenu, products));
			var skuToVariantIds = PopulateSkuToVariantId(mrdMenu);
			PopulateAddOnGroupAndItems(mrdMenu, products, skuToVariantIds);

			//var jsonData = JsonConvert.SerializeObject(mrdMenu);
			//System.IO.File.WriteAllText(@"C:\Users\Stefan\Desktop\MenuGeneration\MrD-Output.txt", jsonData);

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

		private IEnumerable<RelatedProduct> PopulateMainItemsForAddOns(Item meal, IEnumerable<IGrouping<string, Product>> products)
		{
			var mainItemsDisplayOrder = meal.variants.FirstOrDefault().options.Count > 5 ? new List<int> { 0, 1, 2, 3 } : new List<int> { 0, 1, 2, 3, 4 };
			var meals = products.Where(x => x.Key == meal.name).FirstOrDefault();
			var relatedProducts = meals.Select(x => x.RelatedProducts).FirstOrDefault();
			
			return relatedProducts.Where(x => mainItemsDisplayOrder.Contains(x.DisplayOrder));
		}

		private Section PopulateItemForAddOn(Section addOnSection, MrDMenu mrdMenu, IEnumerable<IGrouping<string, Product>> products)
		{

			foreach (var section in mrdMenu.sections)
			{
				if (section.name == "Family Meals")
				{
					foreach (var meal in section.items)
					{
						var mainAddOnItems = PopulateMainItemsForAddOns(meal, products);

						foreach (var addOnItem in mainAddOnItems)
						{
							foreach (var relatedProduct in addOnItem.RelatedProducts)
							{
								addOnSection.items.Add(CreateItemForAddOn(relatedProduct, mrdMenu));
							}
						}
					}
				}
			}
			return addOnSection;
		}

		private Dictionary<string, int> PopulateSkuToVariantId(MrDMenu mrdMenu)
		{
			var menuSkuToVariantId = new Dictionary<string, int>();
			foreach (var section in mrdMenu.sections)
			{
				foreach (var item in section.items)
				{
					foreach (var variant in item.variants)
					{
						if (!menuSkuToVariantId.ContainsKey(variant.sku))
						{
							menuSkuToVariantId.Add(variant.sku, variant.id);
						}
					}
				}
			}
			return menuSkuToVariantId;
		}

		private void PopulateAddOnGroupAndItems(MrDMenu mrdMenu, IEnumerable<IGrouping<string, Product>> products, Dictionary<string, int> menuSkuToVariantIds)
		{

			foreach (var section in mrdMenu.sections)
			{
				if(section.name == "Family Meals")
				{
					foreach(var meal in section.items)
					{
						var mainAddOnItems = PopulateMainItemsForAddOns(meal, products);

						foreach (var addOnItem in mainAddOnItems)
						{
							var addOnGroup = CreateAddOnGroup(addOnItem.Title, addOnItem.DisplayOrder);
							foreach (var product in addOnItem.RelatedProducts)
							{
								if (menuSkuToVariantIds.ContainsKey(product.ProductId))
								{
									var variantId = menuSkuToVariantIds[product.ProductId];
									if (variantId != 0)
									{
										addOnGroup.items.Add(CreateAddOnItems(variantId, product, addOnItem));
									}
								}
							}
							if (addOnGroup.items.Count > 0)
							{
								mrdMenu.addons.Add(addOnGroup);
								foreach (var variant in meal.variants)
									variant.addons.Add(new AddOnReference(addOnGroup));
							}
						}
					}
					
				}
			}
		}

		private AddonItem CreateAddOnItems(int variantId, Product product, RelatedProduct addOnItem)
		{
			return new AddonItem()
			{
				id = _uniqueNumberGenerator.Next(),
				variant_id = variantId,
				sku = product.ProductId,
				send_down_extras = true,
				send_down_options = true,
				price = product.Title.Contains(Utilities.Constants.PlantBasedBurger) ? (float)product.Price - (float)addOnItem.RelatedProducts.FirstOrDefault().Price : 0
			};
		}

		private Item CreateItemForAddOn(RelatedProduct product, MrDMenu menu)
		{
			var item = new Item()
			{
				id = _uniqueNumberGenerator.Next(),
				sku = _uniqueNumberGenerator.Next().ToString(),
				name = product.Title,
				description = product.MarketingDescription,
				visible = true,
				variants = new List<MrD.Menu.Variant>
				{
					new MrD.Menu.Variant
					{
						id = _uniqueNumberGenerator.Next(),
						name= product.Title,
						price= (float)product.Price,
						sku = product.ProductId,
						visible = true
					}
				},
				options = new List<Option>()
			};

			if (product.RelatedProducts.Any())
			{
				foreach (var relatedProduct in product.RelatedProducts)
				{
					var options = CreateOption(relatedProduct);
					options.ForEach(option => menu.options.Add(option));
					item.variants.FirstOrDefault().options.AddRange(options.Select(x => new OptionReference(x)));
				}
			}
			
			return item;
		}

		private Item CreateItem(IGrouping<string, Product> productGroup, IEnumerable<string> fileNames) =>
			new()
			{
				id = _uniqueNumberGenerator.Next(),
				sku = _uniqueNumberGenerator.Next().ToString(),
				name = productGroup.Key,
				description = productGroup.OrderBy(x => x.Description.Length).Last().Description,
				image_url = CreateImageUrl(FindMatchingFileName(productGroup, fileNames)),
				visible = productGroup.All(x => x.IsVisible)
			};

		void LogWarningIfTrue(bool writeLog, IGrouping<string, Product> product)
		{
			if (writeLog)
			{
				_logger.LogWarning($"Condition not met for: {product.Key}");
				if (product.FirstOrDefault() is not null)
				{
					_logger.LogWarning($"		ProductId:{product.FirstOrDefault()?.ProductId}");
					_logger.LogWarning($"		ObjectNumber:{product.FirstOrDefault()?.ObjectNumber}");
				}
			}
		}

		private List<Option> CreateOptionForMainItem(RelatedProduct relatedProduct)
		{
			var optionCategoryList = new List<Option>();

			var optionCategory = new Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = relatedProduct.Title,
				label = relatedProduct.MarketingDescription,
				minimum_select = relatedProduct.IsMandatory ? 1 : 0,
				maximum_select = relatedProduct.Quantity,
				sku = relatedProduct.ProductId,
				orderindex = relatedProduct.DisplayOrder
			};

			var relatedProducts = relatedProduct.RelatedProducts;
			CreateOptionItem(optionCategory, relatedProducts);
			optionCategoryList.Add(optionCategory);

			return optionCategoryList;
		}

		private List<Option> CreateOption(RelatedProduct relatedProduct)
		{	
			var optionCategoryList = new List<Option>();
			
			var optionCategory = new Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = relatedProduct.Title,
				label = relatedProduct.MarketingDescription,
				minimum_select = relatedProduct.IsMandatory ? 1 : 0,
				maximum_select = relatedProduct.Quantity,
				sku = relatedProduct.ProductId,
				orderindex = relatedProduct.DisplayOrder
			};

			var relatedProducts =
				(relatedProduct.RelatedProducts.Any() && relatedProduct.RelatedProducts.First().RelatedProducts.Any())
					? relatedProduct.RelatedProducts.Where(x => x.IsSaleable).SelectMany(x => x.RelatedProducts)
					: relatedProduct.RelatedProducts.Where(x => x.IsSaleable);

			CreateOptionItem(optionCategory, relatedProducts);
			optionCategoryList.Add(optionCategory);
			
			return optionCategoryList;
		}

		private Option CreateOptionItem(Option optionCategory, IEnumerable<RelatedProduct> relatedProducts)
		{
			var defaultProductPrice = relatedProducts.Any(x => x.IsDefault)
				? relatedProducts.First(x => x.IsDefault).Price
				: relatedProducts.Count() == 1 && !relatedProducts.Any(x => x.IsDefault)
				? relatedProducts.FirstOrDefault().Price
				: 0;

			foreach (var option in relatedProducts.OrderBy(x => x.DisplayOrder))
			{
				optionCategory.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					orderindex = option.DisplayOrder,
					name = option.Title,
					sku = option.ProductId,
					_default = option.IsDefault,
					price = (float)(option.Price - defaultProductPrice)
				});

				if (option.Price - defaultProductPrice < 0)
				{
					_logger.LogError($"Product has negative price {option.ProductId}");
				}
			}
			return optionCategory;
		}

		private List<Option> MainItemOptions(RelatedProduct relatedProduct, bool isFamilyMeal = false)
		{
			List<Option> options = new List<Option>();

			foreach (var optionCategory in relatedProduct.RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
			{
				Option category = new Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = optionCategory.Title,
					maximum_select = optionCategory.Quantity,
					minimum_select = optionCategory.IsMandatory ? 1 : 0,
					sku = isFamilyMeal ? $"{optionCategory.ProductId}-{relatedProduct.ProductId}" : optionCategory.ProductId,
					label = optionCategory.MarketingDescription
				};

				var relatedProducts = (optionCategory.RelatedProducts.Any() &&
															  optionCategory.RelatedProducts.First().RelatedProducts.Any())
					? optionCategory.RelatedProducts.SelectMany(x => x.RelatedProducts)
					: optionCategory.RelatedProducts;

				foreach (var option in relatedProducts.Where(x => x.IsSaleable).OrderBy(x => x.DisplayOrder))
				{
					category.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = option.Title,
						sku = option.ProductId,
						_default = option.IsDefault,
						price = (float)option.Price
					});
				}

				options.Add(category);
			}

			return options;
		}
	}
}
