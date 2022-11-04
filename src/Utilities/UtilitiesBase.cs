using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	internal abstract class UtilitiesBase
	{
		protected readonly OHEICSService _service;
		protected MenuRootCategory _menu;

		public UtilitiesBase(OHEICSService service)
		{
			_service = service;
		}

		protected List<string> ids = new();
		protected List<(string Id, string Name)> menuItems = new();
		protected List<string> imageIds = new();

		protected async Task<IEnumerable<Product>> GetProducts(string storeId,List<string> rootCategories)
		{
			_menu = _menu ?? (await _service.GetMenu(storeId).ConfigureAwait(false)).Value;
			
			var categories = _menu.Categories.Where(c => rootCategories.Contains(c.Categoryid));

			if (!categories.Any())
			{
				categories = _menu.Categories.SelectMany(x => x.Categories)
					.Where(c => rootCategories.Contains(c.Categoryid));
			}
			else
			{
				categories = categories.SelectMany(x => x.Categories);
			}

			return categories.SelectMany(x => x.Products)
							 .Where(y => !y.Title.Contains("Template"))
							 .Where(y => !string.IsNullOrEmpty(y.ProductId));
		}

		protected async Task<IEnumerable<IGrouping<string, Product>>> GetProducts(string storeId, List<string> rootCategories, Func<Product,string>groupBy)
		{
			var products = await GetProducts(storeId,rootCategories);
			return products.GroupBy(groupBy);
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
