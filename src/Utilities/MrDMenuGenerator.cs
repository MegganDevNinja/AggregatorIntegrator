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
		private readonly MrDRSSPService _mrdService;
		private readonly List<string> condimentIds = new();
		private readonly List<string> condimentCategoryIds = new();
		private string _imageBaseUrl = String.Empty;
		private readonly UniqueId _uniqueNumberGenerator = new ();

		public MrDMenuGenerator(OHEICSService service, MrDRSSPService mrdService) : base(service)
		{
			_mrdService = mrdService;
		}

		public async Task<MrDMenu> GenerateMrDMenu(string storeId, bool uploadMenu, string imageBaseUrl)
		{
			_imageBaseUrl = imageBaseUrl;
			var symphonyProducts = await GetMenuForAggregatorWithHierarchy(storeId).ConfigureAwait(false);
			var mrdMenu = GetMrDMenu(symphonyProducts, true);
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
		/// To calculate the minimum, I need the price of the protien, as well as the minimum price of modifiers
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
									.Sum(y => y.RelatedProducts.Min(r => r.Price));
			var minimumSandwichPrice =
				product.RelatedProducts.First(x => x.DisplayOrder == 0).RelatedProducts.First().Price;

			return (float)(minimumModifierPrice + minimumSandwichPrice);
		}

		private MrDMenu GetMrDMenu(IEnumerable<IGrouping<string, Product>> meals, bool includeModifiers)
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
					media = new Media()
					{
						mime_type = "image/jpeg'",
						base_url = $"{_imageBaseUrl}",
						filename = $"{variantMeal.First().ProductId}.jpg"
					},
					visible = variantMeal.All(x => x.IsVisible)
				};
				foreach(Product product in variantMeal)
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
			
			return mrdMenu;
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

			foreach (var option in product.RelatedProducts)
			{
				optionCategory.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = option.Title,
					sku = option.ProductId,
					_default = option.IsDefault,
					price = (float)option.Price
				});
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

				foreach (var option in optionCategory.RelatedProducts)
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
