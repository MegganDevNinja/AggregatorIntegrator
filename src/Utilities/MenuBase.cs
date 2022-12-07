using System.Collections.Concurrent;
using System.Linq;
using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Client;
using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	public abstract class MenuBase
	{
		private static SemaphoreSlim menuSempahore = new SemaphoreSlim(1,1);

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
		private static Func<Product, string> GroupByExcluding(params string[] exclusions) => product =>
								exclusions.Any(x => product.Title.Contains(x))
								? product.Title.Replace(exclusions.First(x => product.Title.Contains(x)), string.Empty).Trim()
								: product.Title;

		protected async Task<Result<IEnumerable<IGrouping<string, Product>>>> MenuItems(string storeId, OrderAggregator orderAggregator)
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
				return Result.Combine(completedRequest).ConvertFailure<IEnumerable<IGrouping<string, Product>>>();
			}

			return Result.Success(meals.Value.Concat(drinks.Value.Concat(sides.Value)));
		}

		private async Task<Result<IEnumerable<Product>>> GetProducts(string storeId, List<string> rootCategories, OrderAggregator orderAggregator)
		{
			try
			{
				if(!_cachedMenu.ContainsKey(storeId))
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

		private async Task<Result<IEnumerable<IGrouping<string, Product>>>> GetProducts(string storeId, List<string> rootCategories, Func<Product, string> groupBy, OrderAggregator orderAggregator)
		{
			var products = await GetProducts(storeId, rootCategories, orderAggregator);
			return products.Map(x => x.GroupBy(groupBy));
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
