using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MrD;
using MrD.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.OHEICS.Order;
using CSharpFunctionalExtensions;
using Common;
using AggregatorIntegrator.Contracts;

namespace Utilities
{
	internal class UniqueId
	{
		private int lastNumber = 100000;

		public int Next()
		{
			return lastNumber++;
		}
	}

	internal class MrDMenuGenerator : UtilitiesBase
	{
		private readonly ILogger<MrDMenuGenerator> _logger;
		private readonly MrDRSSPService _mrdService;
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private string _imageBaseUrl = String.Empty;
		private readonly UniqueId _uniqueNumberGenerator = new();

		public MrDMenuGenerator(ILogger<MrDMenuGenerator> logger, OHEICSService service, MrDRSSPService mrdService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(service)
		{
			_logger = logger;
			_mrdService = mrdService;
			_blobStorageClient = blobStorageClient;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		public async Task UpdateMrDMenus()
		{
			var menuTypeGenerations = _menuGenerationSettings.UploadSettings.MenuTypeToStoreMapping
				.Select(
					async x => await GenerateMrDMenu(x.StoreId, x.MenuType,OrderAggregator.MrD)
					.Check(async menu => await UploadMenu(menu))
					);

			foreach (var task in menuTypeGenerations)
			{
				await task.ConfigureAwait(false);
			}

			//await Task.WhenAll(menuTypeGenerations);
		}
		private static Func<Product, string> GroupByExcluding(params string[] exclusions) => product => exclusions.Any(x => product.Title.Contains(x))
		? product.Title.Replace(exclusions.First(x => product.Title.Contains(x)), string.Empty).Trim()
		: product.Title;

		private async Task<Result> UploadMenu(MrDMenu menu)
		{
			var menuResult = await _mrdService.UploadMenu(menu).ConfigureAwait(false);
			if (!menuResult.IsSuccess)
			{
				_logger.LogError(menuResult.Error);
			}
			else
			{
				_logger.LogInformation($"MrD Menu uploaded id:{menuResult.Value}");
			}
			return menuResult;
		}
		private async Task<Result<MrDMenu>> GenerateMrDMenu(string storeId, string menuType, OrderAggregator orderAggregator)
		{
			var mealProducts = GetProducts(storeId, new() { "2991", "3018" }, GroupByExcluding("Meal Large", "Meal Medium", "Meal Small"), orderAggregator);
			var drinkProducts = GetProducts(storeId, new() { "2981" }, GroupByExcluding("Large", "Medium", "Small"), orderAggregator);
			var sideProducts = GetProducts(storeId, new() { "3007" }, GroupByExcluding("Large", "Medium", "Small"), orderAggregator);

			var meals = await mealProducts;
			var drinks = await drinkProducts;
			var sides = await sideProducts;

			Result[] completedRequest = { meals, drinks, sides };

			if (Result.Combine(completedRequest).IsFailure)
			{
				return Result.Combine(completedRequest).ConvertFailure<MrDMenu>();
			}

			var menuItems = meals.Value.Concat(drinks.Value.Concat(sides.Value));
								
			var availableFiles = await _blobStorageClient.FileNames().ToListAsync();
			
			//System.IO.File.WriteAllText("mrdmenu.json", JsonConvert.SerializeObject(mrdMenu, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
			return GetMrDMenu(menuItems, availableFiles, menuType);
		}

		public async Task WriteOHEICSMenu(string storeId, OrderAggregator orderAggregator)
		{
			var menu = await _service.GetMenu(storeId,orderAggregator).ConfigureAwait(false);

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
									.Sum(y => (y.RelatedProducts.Length > 1) ? y.RelatedProducts.FirstOrDefault(x => x.IsDefault)?.Price : y.RelatedProducts.FirstOrDefault()?.Price);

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
			fileName => fileName is not null ? $"{_imageBaseUrl}/{fileName}" : String.Empty;

		Variant CreateVariant(Product product, Action<Option> AddOptionToMenu)
		{
			if (product.IsMeal)
			{
				var variant = new Variant()
				{
					id = _uniqueNumberGenerator.Next(),
					name = product.Title,
					sku = product.IsMeal ? $"{product.ProductId}-{product.RelatedProducts.First(x => x.DisplayOrder == 0).RelatedProducts[0].ProductId}" : product.ProductId,
					price = MinimumPrice(product),
					visible = product.IsVisible
				};

				if (product.HasMainRelatedItem)
				{
					var mainItemOptions = MainItemOptions(product.MainRelatedItem.RelatedProducts[0]);
					mainItemOptions.ForEach(option => AddOptionToMenu(option));
					variant.options.AddRange(mainItemOptions.Select(x => new OptionReference(x)));
				}

				if (product.OtherRelatedItems.Any())
				{
					var options = product.OtherRelatedItems.Select(x => CreateOption(x)).ToList();
					variant.options.AddRange(options.Select(x => new OptionReference(x)));
					options.ForEach(option => AddOptionToMenu(option));
				}

				return variant;
			}

			return new Variant()
			{
				name = product.Title,
				price = (float)product.Price,
				sku = product.ProductId,
				visible = product.IsVisible
			};
		}

		private Item CreateMeal(Func<IGrouping<string, Product>, Item> createParentItem, Action<Option> AddOptionToMenu, IGrouping<string, Product> mealProducts)
		{
			Item meal = createParentItem(mealProducts);

			LogWarningIfTrue(string.IsNullOrEmpty(meal.image_url), mealProducts);

			meal.variants.AddRange(mealProducts.Select(x => CreateVariant(x, AddOptionToMenu)));

			return meal;
		}

		private MrDMenu GetMrDMenu(IEnumerable<IGrouping<string, Product>> products, List<string> fileNames, string menuType)
		{
			var mrdMenu = new MrDMenu
			{
				name = $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()}",
				menu_type = menuType
			};

			foreach (var section in _menuGenerationSettings.SectionMappings)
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
					_logger.LogWarning($"		ProductId:{product.FirstOrDefault().ProductId}");
					_logger.LogWarning($"		ObjectNumber:{product.FirstOrDefault().ObjectNumber}");
				}
			}
		}

		private Option CreateOption(RelatedProduct product)
		{
			Option optionCategory = new Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = product.Title,
				label = product.MarketingDescription,
				minimum_select = product.IsMandatory ? 1 : 0,
				maximum_select = product.Quantity,
				sku = product.ProductId,
				orderindex = product.DisplayOrder
			};

			var relatedProducts =
				(product.RelatedProducts.Any() && product.RelatedProducts.First().RelatedProducts.Any())
					? product.RelatedProducts.SelectMany(x => x.RelatedProducts)
					: product.RelatedProducts;

			var defaultProductPrice = relatedProducts.Any(x => x.IsDefault)
				? relatedProducts.First(x => x.IsDefault).Price
				: 0;

			foreach (var option in relatedProducts)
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

		private List<Option> MainItemOptions(RelatedProduct product)
		{
			List<Option> options = new List<Option>();

			foreach (var optionCategory in product.RelatedProducts.OrderBy(x => x.DisplayOrder).Where(x => x.IsSaleable))
			{
				Option category = new Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = optionCategory.Title,
					maximum_select = optionCategory.Quantity,
					minimum_select = optionCategory.IsMandatory ? 1 : 0,
					sku = optionCategory.ProductId,
					label = optionCategory.MarketingDescription
				};

				var relatedProducts = (optionCategory.RelatedProducts.Any() &&
															  optionCategory.RelatedProducts.First().RelatedProducts.Any())
					? optionCategory.RelatedProducts.SelectMany(x => x.RelatedProducts)
					: optionCategory.RelatedProducts;

				foreach (var option in relatedProducts.Where(x => x.IsSaleable))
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
