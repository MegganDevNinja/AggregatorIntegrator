using System;
using System.Collections.Generic;
using System.Linq;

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
		public string Categoryid { get; set; }
		public Category[] Categories { get; set; }
		public Product[] Products { get; set; }
	}

	public class Product
	{
		public string Title { get; set; }
		public Category ParentCategory { get; private set; }
		public int Id { get; set; } 
		public int DisplayOrder { get; set; }
		public string ProductId { get; set; }
		public bool IsVisible { get; set; }
		public bool IsDefault { get; set; }
		public double Price { get; set; }
		public string Description { get; set; }
		public string MarketingDescription { get; set; }
		public bool IsPromo { get; set; }
		public bool IsAlacartePromoPricing { get; set; }
		public bool IsLargePromoPricing { get; set; }
		private RelatedProduct[] _relatedProducts = new RelatedProduct[0];
		public RelatedProduct[] RelatedProducts 
		{
			get 
			{
				return _relatedProducts.Select(x => (RelatedProduct)x.With(ParentCategory)).ToArray();
			}
			set 
			{
				_relatedProducts = value;
			}
		}
		public KeyValuePair[] ProductKeyValuePairList { get; set; }
		public int ObjectNumber => ProductKeyValuePairList is not null && ProductKeyValuePairList.Any(x => x.key == "MenuItemNum") ? Convert.ToInt32(ProductKeyValuePairList.Where(x => x.key == "MenuItemNum" || x.key == "MenuObjectNumber").FirstOrDefault()?.value) : 0;

		public bool IsMeal => RelatedProducts is not null &&
							  RelatedProducts.Length >= 2 &&
							  RelatedProducts.Any(x => x.DisplayOrder == 0) &&
		                      RelatedProducts.First(x => x.DisplayOrder == 0).RelatedProducts.Length == 1;

		public bool IsFamilyMeal => IsMeal && RelatedProducts.Length > 5;

		Func<RelatedProduct, bool> mainRelatedItem => (x) => x.DisplayOrder == 0;

		public bool HasMainRelatedItem => RelatedProducts is not null && RelatedProducts.Any(mainRelatedItem) && RelatedProducts.FirstOrDefault(mainRelatedItem).RelatedProducts.Length > 0;

		public bool GourmetSandwich => RelatedProducts.Any(x => x.DisplayOrder == 0);

		public bool MealNoVariants => RelatedProducts.Count() == 4;

		public RelatedProduct MainRelatedItem => RelatedProducts is not null && RelatedProducts.Any() ? RelatedProducts.FirstOrDefault(mainRelatedItem) : new RelatedProduct();

		public IEnumerable<RelatedProduct> OtherRelatedItems => RelatedProducts.Where(x => x.DisplayOrder != 0
														&& x.RelatedProducts.Length > 0
														&& x.IsSaleable);

		public double PriceInRandsAndCents => Price * 100;


		public Product With(Category category)
		{
			var appendedProduct = (Product)this.MemberwiseClone();
			appendedProduct.ParentCategory = category;
			
			return appendedProduct;
		}
	}

	public class RelatedProduct : Product
	{
		public bool IsSaleable { get; set; }
		public int Quantity { get; set; }
		public bool IsMandatory { get; set; }

		public bool IsDefault { get; set; }

	}

	public class KeyValuePair
	{
		public string key { get; set; }
		public string value { get; set; }
	}
}
