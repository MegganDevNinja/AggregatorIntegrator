using Newtonsoft.Json;

namespace PoS.OHEICS.Order
{
    internal class GetCategoryAndStartOrderResponse : ResponseBase<MenuRootCategory>
    {
    }
    public class MenuRootCategory
    {
		public Category[] Categories { get; set; }
    }

	public class Category
	{
		public string Title { get; set; }
		public string ProductId { get; set; }
		public Category[] Categories { get; set; }
		public Product[] Products { get; set; }
	}

	public class Product
	{
		public string Title { get; set; }
		public string ProductId { get; set; }
	}
}
