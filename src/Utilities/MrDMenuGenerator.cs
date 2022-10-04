using Microsoft.Extensions.Logging;
using MrD;
using MrD.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.OHEICS.Order;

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
		private string _imageBaseUrl = String.Empty;
		private readonly UniqueId _uniqueNumberGenerator = new ();

		public MrDMenuGenerator(ILogger<MrDMenuGenerator> logger,OHEICSService service, MrDRSSPService mrdService, BlobStorageClient blobStorageClient) : base(service)
		{
			_logger = logger;
			_mrdService = mrdService;
			_blobStorageClient = blobStorageClient;
		}

		private static Func<Product, string> GroupByExcluding(params string[] exclusions) => product =>  exclusions.Any(x => product.Title.Contains(x)) 
				? product.Title.Replace(exclusions.First(x => product.Title.Contains(x)), string.Empty).Trim() 
				: product.Title;
		
		public async Task<MrDMenu> GenerateMrDMenu(string storeId, bool uploadMenu, string imageBaseUrl)
		{
			_imageBaseUrl = imageBaseUrl;
			var meals = await GetProducts(storeId, new() { "2991", "3018" }, GroupByExcluding("Meal Large","Meal Medium","Meal Small"));

			var drinks = await GetProducts(storeId, new() { "2981" }, GroupByExcluding("Large", "Medium", "Small"));

			var sides = await GetProducts(storeId, new() { "3010" }, GroupByExcluding("Large", "Medium", "Small"));

			var availableFiles = await _blobStorageClient.FileNames().ToListAsync();

			var mrdMenu = GetMrDMenu(meals, drinks, sides, availableFiles);
			System.IO.File.WriteAllText("mrdmenu.json", JsonConvert.SerializeObject(mrdMenu, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
			if (uploadMenu)
				Console.WriteLine(await _mrdService.UploadMenu(mrdMenu).ConfigureAwait(false));
			return mrdMenu;
		}
		
		public async Task WriteOHEICSMenu(string storeId)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);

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
			if (!product.IsMeal)
			{
				return (float)product.Price;
			}

			var minimumModifierPrice = (float)product.RelatedProducts
									.Where(x => x.DisplayOrder != 0)
									.Sum(y => y.RelatedProducts.First(x => x.IsDefault).Price);
			var minimumSandwichPrice =
				product.RelatedProducts.First(x => x.DisplayOrder == 0).RelatedProducts.First().Price;

			return (float)(minimumModifierPrice + minimumSandwichPrice);
		}

		private static Func<IEnumerable<Product>, IEnumerable<string>, string?> FindMatchingFileName =>
			(products, fileNames) =>
				fileNames.FirstOrDefault(x => products.Any(y => x.Contains(y.ProductId)));

		private Func<string?, string> CreateImageUrl =>
			fileName => fileName is not null ? $"{_imageBaseUrl}/{fileName}" : String.Empty;

		private MrDMenu GetMrDMenu(IEnumerable<IGrouping<string, Product>> meals, IEnumerable<IGrouping<string, Product>> drinks,IEnumerable<IGrouping<string,Product>> sides, List<string> fileNames)
		{
			var mrdMenu = new MrDMenu
			{
				name = "Our new menu",
				menu_type = "Testing"
			};
			
			var mealsSection = new Section() { name = "Meals", sku = "Meals"};

			foreach (var variantMeal in meals)
			{
				var itemWithLongestDescription = variantMeal.OrderBy(x => x.Description.Length).Last();
					
				Item2 mealItem = new Item2()
				{
					id = _uniqueNumberGenerator.Next(),
					name = variantMeal.Key,
					description = itemWithLongestDescription.Description,
					image_url = CreateImageUrl(FindMatchingFileName(variantMeal, fileNames)),
					visible = variantMeal.All(x => x.IsVisible)
				};

				LogWarningIfTrue(string.IsNullOrEmpty(mealItem.image_url),variantMeal);

				foreach(Product product in variantMeal.Where(x => !string.IsNullOrEmpty(x.ProductId)))
				{
					var variant = new Variant()
					{
						id = _uniqueNumberGenerator.Next(),
						name = product.Title,
						sku = product.IsMeal ? $"{product.ProductId}-{product.RelatedProducts.First(x => x.DisplayOrder == 0).RelatedProducts[0].ProductId}" : product.ProductId,
						price = MinimumPrice(product),
						visible = product.IsVisible
					};

					if (product.RelatedProducts.Any(x => x.DisplayOrder == 0))
					{
						var sandwichItem = product.RelatedProducts.First(x => x.DisplayOrder == 0);
						if (sandwichItem.RelatedProducts.Length > 0)
						{
							var sandwichOptions = AsSandwichOption(sandwichItem.RelatedProducts[0]);
							foreach (var sandwichOption in sandwichOptions)
							{
								variant.options.Add(new Option1()
								{
									id = sandwichOption.id,
									name = sandwichOption.name
								});

								mrdMenu.options.Add(sandwichOption);
							}
						}
					}

					if (product.RelatedProducts.Length > 1)
					{
						foreach (var mealOptions in product.RelatedProducts.Where(x => x.DisplayOrder != 0 
							         && x.RelatedProducts.Length > 0
							         && x.IsSaleable))
						{
							var option = AsOption(mealOptions);
							variant.options.Add(new Option1()
							{
								id = option.id,
								name = option.name
							});
							mrdMenu.options.Add(option);
						}
					}
					mealItem.variants.Add(variant);
				}
				mealsSection.items.Add(mealItem);
			}

			mrdMenu.sections.Add(mealsSection);

			var drinksSection = new Section() { name = "Drinks", sku = "Drinks" };

			foreach (var drinkVariants in drinks)
			{
				var itemWithLongestDescription = drinkVariants.OrderBy(x => x.Description.Length).Last();
				Item2 drink = new Item2()
				{
					id = _uniqueNumberGenerator.Next(),
					name = drinkVariants.Key,
					description = itemWithLongestDescription.Description,
					image_url = CreateImageUrl(FindMatchingFileName(drinkVariants,fileNames)),
					visible = drinkVariants.All(x => x.IsVisible)
				};

				LogWarningIfTrue(string.IsNullOrEmpty(drink.image_url),drinkVariants);

				foreach (var drinkVariant in drinkVariants)
				{
					drink.variants.Add(new Variant()
					{
						name = drinkVariant.Title,
						price = (float)drinkVariant.Price,
						sku = drinkVariant.ProductId,
						visible = drinkVariant.IsVisible
					});		
				}

				drinksSection.items.Add(drink);
			}

			mrdMenu.sections.Add(drinksSection);

			Section sidesSection = new Section() { name = "Sides", sku = "Sides" };


			foreach (var sideGroup in sides)
			{
				var itemWithLongestDescription = sideGroup.OrderBy(x => x.Description.Length).Last();

				Item2 sideItem = new Item2()
				{
					id = _uniqueNumberGenerator.Next(),
					name = sideGroup.Key,
					description = itemWithLongestDescription.Description,
					image_url = CreateImageUrl(FindMatchingFileName(sideGroup, fileNames)),
					visible = sideGroup.All(x => x.IsVisible)
				};

				foreach (var sideVariant in sideGroup)
				{
					sideItem.variants.Add(new Variant()
					{
						name = sideVariant.Title,
						price = (float)sideVariant.Price,
						sku = sideVariant.ProductId,
						visible = sideVariant.IsVisible
					});
				}

				sidesSection.items.Add(sideItem);
			}

			mrdMenu.sections.Add(sidesSection);

			return mrdMenu;
		}

		void LogWarningIfTrue(bool writeLog, IGrouping<string, Product> product) 
		{
			if (writeLog)
			{
				_logger.LogWarning($"No image found for: {product.Key}");
				if (product.FirstOrDefault() is not null)
				{
					_logger.LogWarning($"		ProductId:{product.FirstOrDefault().ProductId}");
					_logger.LogWarning($"		ObjectNumber:{product.FirstOrDefault().ObjectNumber}");
				}
			}
		}

		private Option AsOption(RelatedProduct product)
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

		private List<Option> AsSandwichOption(RelatedProduct product)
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
