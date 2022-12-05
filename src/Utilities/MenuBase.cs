using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;
using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	public abstract class MenuBase
	{
		protected readonly OHEICSService _service;
		protected (MenuRootCategory menuRoot, string storeid) _cachedMenu;

		public MenuBase(OHEICSService service)
		{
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
			if (_cachedMenu.menuRoot is null || storeId != _cachedMenu.storeid)
			{
				var menu = await _service.GetMenu(storeId, orderAggregator).ConfigureAwait(false);
				if (menu.IsFailure)
				{
					return menu.ConvertFailure<IEnumerable<Product>>();
				}
				_cachedMenu = new(menu.Value, storeId);
			}

			var categories = _cachedMenu.menuRoot.Categories.Where(c => rootCategories.Contains(c.Categoryid));

			if (!categories.Any())
			{
				categories = _cachedMenu.menuRoot.Categories.SelectMany(x => x.Categories)
					.Where(c => rootCategories.Contains(c.Categoryid));
			}
			else
			{
				categories = categories.SelectMany(x => x.Categories);
			}

			return Result.Success(categories.SelectMany(x => x.Products)
							 .Where(y => !y.Title.Contains("Template"))
							 .Where(y => !string.IsNullOrEmpty(y.ProductId)));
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
