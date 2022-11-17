using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;
using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	internal abstract class UtilitiesBase
	{
		protected readonly OHEICSService _service;
		protected (MenuRootCategory menuRoot, string  storeid) _cachedMenu;

		public UtilitiesBase(OHEICSService service)
		{
			_service = service;
		}

		protected List<string> ids = new();
		protected List<(string Id, string Name)> menuItems = new();
		protected List<string> imageIds = new();

		protected async Task<Result<IEnumerable<Product>>> GetProducts(string storeId,List<string> rootCategories, OrderAggregator orderAggregator)
		{
			if (_cachedMenu.menuRoot is null || storeId != _cachedMenu.storeid)
			{
				var menu = await _service.GetMenu(storeId,orderAggregator).ConfigureAwait(false);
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

		protected async Task<Result<IEnumerable<IGrouping<string, Product>>>> GetProducts(string storeId, List<string> rootCategories, Func<Product,string>groupBy, OrderAggregator orderAggregator)
		{
			var products = await GetProducts(storeId,rootCategories,orderAggregator);
			return products.Map(x => x.GroupBy(groupBy));
		}

		protected void GetIds(MenuRootCategory menuRootCategory)
		{
			foreach (var item in menuRootCategory.Categories)
			{
				GetCategories(item);
			}
		}

		protected void GetCategories(Category category)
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

		protected void GetProduct(Product product)
		{
			ids.Add(product.ProductId);
			if (!menuItems.Contains((product.ProductId, product.Title)))
				menuItems.Add((product.ProductId, product.Title));
			foreach (var rel in product.RelatedProducts)
			{
				GetRelatedProducts(rel);
			}
		}

		protected void GetRelatedProducts(Product product)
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
