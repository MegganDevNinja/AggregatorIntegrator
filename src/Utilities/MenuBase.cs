using System.Collections.Concurrent;
using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using PoS;
using PoS.OHEICS.Order;
using Product = PoS.OHEICS.Order.Product;
namespace Utilities
{
	public abstract class MenuBase
	{
		private static SemaphoreSlim menuSempahore = new SemaphoreSlim(1, 1);

		private readonly ILogger<MenuBase> _logger;
		protected readonly OHEICSService _service;
		private static readonly ConcurrentDictionary<string, MenuRootCategory> _cachedMenu = new ConcurrentDictionary<string, MenuRootCategory>();

		public MenuBase(ILogger<MenuBase> logger, OHEICSService service)
		{
			_logger = logger;
			_service = service;
		}

		protected List<string> ids = new();
		protected List<(string Id, string Name)> menuItems = new();
		protected List<string> imageIds = new();
		public string MenuName = $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()}";

		//private static Func<Product, string> GroupByExcluding(params string[] exclusions) => product =>
		//	exclusions.Aggregate(product.Title, (title, exclusion) => 
		//	title.Replace(exclusion,string.Empty)).Trim();

		private static Func<Product, string> GroupByExcluding(params string[] exclusions) => product =>
								exclusions.Any(x => product.Title.Contains(x))
								? product.Title.Replace(exclusions.First(x => product.Title.Contains(x)), string.Empty).Trim()
								: product.Title.Trim();

		protected async Task<Result<IEnumerable<IGrouping<string, Product>>>> MenuItems(string storeId, OrderAggregator orderAggregator, Func<Product, bool> exludePredicate)
		{
			//string[] mealExlusions = new string[] { 
			//	"Meal Large", 
			//	"Meal Medium", 
			//	"Meal Small",
			//	"12 Piece ",
			//	"20 Piece ",
			//	"1 Piece ",
			//	"2 Piece ",
			//	"3 Piece ",
			//	"4 Piece ",
			//	"6 Piece ",
			//	"8 Piece ",
			//	"9 Piece ",
			//	"12 Piece",
			//	"20 Piece",
			//	"1 Piece",
			//	"2 Piece",
			//	"3 Piece",
			//	"4 Piece",
			//	"6 Piece",
			//	"8 Piece",
			//	"9 Piece",
			//	"Large ",
			//	"Medium ",
			//	"Small ",
			//	"Large",
			//	"Medium",
			//	"Small"
			//};
			string[] mealExlusions = new string[] {
				"Meal Large",
				"Meal Medium",
				"Meal Small",
				"Large",
				"Medium",
				"Small"
			};
			string[] drinkExlusions = new string[] {
				"Large", 
				"Medium", 
				"Small",
				" - Pomegranate",
				" - Seville Orange",
				" Orange",
				" - Cranberry",
				"Lemon",
				"Peach",
				"Rasp & Apple",
				"Fruit Punch",
				"Apple",
				"Berry"
			};

			var mealProducts = GetAllowedGroupedProducts(storeId, new() { "2991", "3018" }, GroupByExcluding(mealExlusions), exludePredicate, orderAggregator);
			var drinkProducts = GetAllowedGroupedProducts(storeId, new() { "2981" }, GroupByExcluding(drinkExlusions), exludePredicate, orderAggregator);

			var meals = await mealProducts;
			var drinks = await drinkProducts;

			Result[] completedRequest = { meals, drinks };

			if (Result.Combine(completedRequest).IsFailure)
			{
				return Result.Combine(completedRequest).ConvertFailure<IEnumerable<IGrouping<string, Product>>>();
			}

			return Result.Success(meals.Value.Concat(drinks.Value));
		}

		private async Task<Result<IEnumerable<Product>>> GetProducts(string storeId, List<string> rootCategories, OrderAggregator orderAggregator)
		{
			try
			{
				if (!_cachedMenu.ContainsKey(storeId))
				{
					await menuSempahore.WaitAsync();
				}

				if (!_cachedMenu.ContainsKey(storeId))
				{

					var menu = await _service.GetMenu(storeId, orderAggregator).ConfigureAwait(false);
					if (menu.IsFailure)
					{
						return menu.ConvertFailure<IEnumerable<Product>>();
					}

					_cachedMenu.AddOrUpdate(storeId, menu.Value, (storeId, menu) =>
					{
						var errorMessage = $"Operational error, menu exists {storeId}";
						_logger.LogError(errorMessage);
						throw new InvalidOperationException(errorMessage);
					});
				};

				var categories = _cachedMenu[storeId].Categories.Where(c => rootCategories.Contains(c.Categoryid));

				if (!categories.Any())
				{
					categories = _cachedMenu[storeId].Categories.SelectMany(x => x.Categories)
						.Where(c => rootCategories.Contains(c.Categoryid));
				}
				else
				{
					categories = categories.SelectMany(x => x.Categories);
				}

				return Result.Success(categories.SelectMany(x => x.Products, (category, product) => product.With(category))
								 .Where(y => !y.Title.Contains("Template"))
								 .Where(y => !string.IsNullOrEmpty(y.ProductId)));
			}
			finally
			{
				if (menuSempahore.CurrentCount == 0)
				{
					menuSempahore.Release();
				}
			}
		}
		static Product StripRelatedProducts(Product product, Func<RelatedProduct, bool> exludePredicate)
		{
			var relatedProducts = product.RelatedProducts.Where(exludePredicate).ToList();

			for (int i = 0; i < relatedProducts.Count(); ++i)
			{
				relatedProducts[i] = (RelatedProduct)StripRelatedProducts(relatedProducts[i], exludePredicate);
			}
			
			product.RelatedProducts = relatedProducts.ToArray();

			return product;
		}

		private async Task<Result<IEnumerable<IGrouping<string, Product>>>> GetAllowedGroupedProducts(string storeId, List<string> rootCategories, Func<Product, string> groupBy, Func<Product, bool> exludePredicate, OrderAggregator orderAggregator)
			{
				var products = await GetProducts(storeId, rootCategories, orderAggregator);

				var stripped = products.Value.Select(x => x = StripRelatedProducts(x, exludePredicate));

				return Result.Success(stripped.GroupBy(groupBy));
			}

			protected void GetIds(MenuRootCategory menuRootCategory)
			{
				foreach (var item in menuRootCategory.Categories)
				{
					GetCategories(item);
				}
			}

			private void GetCategories(Category category)
			{
				foreach (var cat in category.Categories)
				{
					GetCategories(cat);
					foreach (var prod in cat.Products)
					{
						if (prod.IsVisible)
						{
							GetProduct(prod);
						}
					}
				}
			}

			private void GetProduct(Product product)
			{
				ids.Add(product.ProductId);
				if (!menuItems.Contains((product.ProductId, product.Title)))
					menuItems.Add((product.ProductId, product.Title));
				foreach (var rel in product.RelatedProducts)
				{
					GetRelatedProducts(rel);
				}
			}

			private void GetRelatedProducts(Product product)
			{
				ids.Add(product.ProductId);
				if (!menuItems.Contains((product.ProductId, product.Title)))
					menuItems.Add((product.ProductId, product.Title));

				foreach (var related in product.RelatedProducts)
				{
					GetRelatedProducts(related);
				}
			}

			protected async Task WriteRelatedProducts(Product product, StreamWriter writer, int indent, string currentIds)
			{
				indent++;
				for (int i = 0; i < indent; i++)
				{
					writer.Write("\t");
				}
				var objNum = product.ProductKeyValuePairList.Where(x => x.key == "MenuItemNum" || x.key == "MenuObjectNumber").FirstOrDefault()?.value;
				currentIds = $"{product.ProductId}";
				await writer.WriteLineAsync($"Modifier: {product.Title} - {objNum} - {currentIds} - {product.Price}").ConfigureAwait(false);

				foreach (var related in product.RelatedProducts)
				{
					await WriteRelatedProducts(related, writer, indent, currentIds);
				}
			}

		}

	}
