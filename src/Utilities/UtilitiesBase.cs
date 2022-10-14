using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	internal abstract class UtilitiesBase
	{
		protected readonly OHEICSService _service;

		public UtilitiesBase(OHEICSService service)
		{
			_service = service;
		}

		protected List<string> ids = new();
		protected List<(string Id, string Name)> menuItems = new();
		protected List<string> imageIds = new();

		protected static List<(int id, string category)> Ranges()
		{
			return new List<(int, string)>
			{
				//(1001000,"Whoppers"),
				(1002000,"Burgers"),
				//(1003000,"Salads (Not Used)"),
				//(1004000,"Chicken & More"),
				//(1005000,"Other Sandwiches (Not Used)"),
				//(1006000,"King Jr Meals"),
				//(1007000,"LTO AND PROMO"),
				//(1008000,"Coupons"),
				//(1009100,"Crew Meals"),
				//(1009200,"Manager Meals"),
				(1013000,"Sides"),
				//(1014000,"Desserts"),
				//(2101000,"Value Size Beverages (Not Used)"),
				(2102000,"Small Size Beverages"),
				(2103000,"Medium Size Beverages"),
				(2104000,"Large Size Beverages"),
				//(2106000,"Kids Size Beverages (Not Used)"),
				//(2200000,"Hot Beverages"),
				//(9000000,"Condiments"),
				//(9251000,"Add’s"),
				//(9252000,"No’s")
			};
		}

		protected List<Product> GetProductsOnly(Category category)
		{
			var prods = new List<Product>();
			if (category.Categories.Any())
			{
				category.Categories.ToList().ForEach(x => prods.AddRange(GetProductsOnly(x)));
			}

			var products = category.Products.Where(x => x.ProductKeyValuePairList.Where(x => x.key == "MenuItemNum" || x.key == "MenuObjectNumber").FirstOrDefault() != null);
			if (products.Any())
			{
				prods.AddRange(products);
				return prods;
			}
			return prods;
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

		protected async Task<IEnumerable<Product>> GetProducts(string storeId,List<string> rootCategories)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);

			var categories = menu.Value.Categories.Where(c => rootCategories.Contains(c.Categoryid));

			if (!categories.Any())
			{
				categories = menu.Value.Categories.SelectMany(x => x.Categories)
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

		protected async Task<List<Product>> GetMenuForAggregator(string storeId)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);
			var categories = menu.Value.Categories.ToList();
			var symphonyProducts = new List<Product>();
			categories.ForEach(x => symphonyProducts.AddRange(GetProductsOnly(x))); // will need to filter the unused categories
			return symphonyProducts;
		}
		
	}
	
}
