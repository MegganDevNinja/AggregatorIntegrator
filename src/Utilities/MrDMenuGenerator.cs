using System.Linq;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MrD;
using MrD.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.OHEICS.Order;


namespace Utilities
{

	public class MrDMenuGenerator : MenuBase
	{
		private readonly ILogger<MrDMenuGenerator> _logger;
		private readonly MrDRSSPService _mrdService;
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly UniqueId _uniqueNumberGenerator = new();

		public MrDMenuGenerator(ILogger<MrDMenuGenerator> logger, OHEICSService service, MrDRSSPService mrdService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, service, menuGenerationSettings)
		{
			_logger = logger;
			_mrdService = mrdService;
			_blobStorageClient = blobStorageClient;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		public async Task UpdateMrDMenus()
		{
			var menuTypeGenerations = _menuGenerationSettings.MrD.MenuDetail
				.Select(
					async menuType => await GenerateMrDMenu(menuType, OrderAggregator.MrD)
					.Check(async menu => await UploadMenu(menu))
					);

			foreach (var task in menuTypeGenerations)
			{
				await task.ConfigureAwait(false);
			}
		}


		private async Task<Result> UploadMenu(MrDMenu menu)
		{
			var menuResult = await _mrdService.UploadMenu(menu).ConfigureAwait(false);
			if (!menuResult.IsSuccess)
			{
				_logger.LogError(menuResult.Error);
			}
			else
			{
				_logger.LogInformation($"MrD Menu type: {menu.menu_type} id:{menuResult.Value} uploaded");
			}
			return menuResult;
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

			var availableFiles = await _blobStorageClient.FileNames().ToListAsync();

			return GetMrDMenu(menuItems.Value, availableFiles,menuDetail.MenuType);
		}

		public async Task WriteOHEICSMenu(string storeId, OrderAggregator orderAggregator)
		{
			var menu = await _service.GetMenu(storeId, orderAggregator).ConfigureAwait(false);

			using var writer = System.IO.File.CreateText("oheicsmenu.json");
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
				var mainItemOptions = MainItemOptions(product.MainRelatedItem.RelatedProducts[0], product);
				mainItemOptions.ForEach(option => AddOptionToMenu(option));
				variant.options.AddRange(mainItemOptions.Select(x => new OptionReference(x)));
			}

			if (product.IsFamilyMeal)
			{
				var familyMealBurgersAndNuggets = new List<int> { 0, 1, 2, 3, 4 };
				foreach (var mainItem in product.RelatedProducts.Where(x => x.HasMainRelatedItem))
				{
					if (familyMealBurgersAndNuggets.Contains(mainItem.DisplayOrder))
					{
						var options = CreateOptionForMainItem(mainItem);
						options.ForEach(option => AddOptionToMenu(option));
						variant.options.AddRange(options.Select(x => new OptionReference(x)));
					}

					foreach (var item in mainItem.RelatedProducts)
					{
						var mainItemOptions = MainItemOptions(item, product);
						mainItemOptions.ForEach(option => AddOptionToMenu(option));
						variant.options.AddRange(mainItemOptions.Select(x => new OptionReference(x)));
					}
					
				}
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
				name = MenuName,
				menu_type = menuType
			};

			foreach (var section in _menuGenerationSettings.SectionMappings.Where(x => x.Items.Any()))
			{
				var menuSection = new Section() { name = section.Title, sku = _uniqueNumberGenerator.Next().ToString() };

				menuSection.items.AddRange(section.Items.Join(products,
															(item) => item,
															(product) => product.Key,
															(section, productGroup) => CreateMeal((p) => CreateItem(p, fileNames), (m) => mrdMenu.options.Add(m), productGroup)));

				if (menuSection.items.Any())
				{
					mrdMenu.sections.Add(menuSection);
				}
			}

			return mrdMenu;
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
					: relatedProduct.ProductId == _menuGenerationSettings.RequiredSection
					? relatedProduct.RelatedProducts.Where(x => x.ProductId == _menuGenerationSettings.RequiredItem)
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
					price = (float)(option.Price - defaultProductPrice),
					//availability = new Availability
					//{
					//	status = option.ProductId == _menuGenerationSettings.DessertJr ? "hidden" : "visible"
					//}
				});

				if (option.Price - defaultProductPrice < 0)
				{
					_logger.LogError($"Product has negative price {option.ProductId}");
				}
			}
			return optionCategory;
		}

		private List<Option> MainItemOptions(RelatedProduct relatedProduct, Product product)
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
					sku = product.IsFamilyMeal ? $"{optionCategory.ProductId}-{relatedProduct.ProductId}" : optionCategory.ProductId,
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
