using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	internal class SymphonyMenuGenerator : UtilitiesBase
	{
		public SymphonyMenuGenerator(OHEICSService service) : base(service)
		{
		}

		public async Task WriteSymphonyMenuItems(string storeId)
		{
			var symphonyProducts = await GetMenuForAggregator(storeId).ConfigureAwait(false);

			using var writer = System.IO.File.CreateText("newmenu.txt");

			await WriteEntiremenu(writer, symphonyProducts, true);
		}

		private async Task WriteEntiremenu(StreamWriter writer, List<Product> symphonyProducts, bool includeModifiers)
		{
			foreach (var range in Ranges().Select((value, i) => new { i, value }))
			{
				writer.WriteLine($"Category: {range.value.category} - {range.value.id}");
				Func<Product, bool> f = x => x.ObjectNumber < Ranges().ElementAt(range.i + 1).id && x.ObjectNumber >= range.value.id;
				if (range.i + 1 == Ranges().Count)
				{
					f = x => x.ObjectNumber >= range.value.id;
				}
				var productType = symphonyProducts.Where(f);
				var alacarteProducts = productType.Where(x => x.ObjectNumber % 2 != 0);

				foreach (var alacarteProduct in alacarteProducts.OrderBy(x => x.ObjectNumber))
				{
					writer.WriteLine($"\t{alacarteProduct.Title}");
					writer.WriteLine($"\t\t{alacarteProduct.Title} - {alacarteProduct.ObjectNumber} - {alacarteProduct.ProductId} - {alacarteProduct.Price}");
					foreach (var related in alacarteProduct.RelatedProducts)
					{
						if (includeModifiers)
							await WriteRelatedProducts(related, writer, 2, "").ConfigureAwait(false);
					}
					var associatedMeals = productType.Where(x => x.ProductId != alacarteProduct.ProductId && x.Title.Contains("Meal") && x.Title.Remove(x.Title.IndexOf("Meal")).Trim() == alacarteProduct.Title.Trim());
					foreach (var meal in associatedMeals)
					{
						writer.WriteLine($"\t\t{meal.Title} - {meal.ObjectNumber} - {meal.ProductId} - {meal.Price}");

						foreach (var related in meal.RelatedProducts)
						{
							if (includeModifiers)
								await WriteRelatedProducts(related, writer, 2, "").ConfigureAwait(false);
						}
					}
				}
			}
		}
	}
}

