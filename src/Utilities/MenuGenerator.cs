using MrD;
using MrD.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	internal class MenuGenerator : UtilitiesBase
	{
		private readonly MrDRSSPService _mrdService;
		private readonly OHEICSService _service;
		private readonly List<string> condimentIds = new();
		private readonly List<string> condimentCategoryIds = new();
		private int optionsIndex = 99;

		private static List<(int id, string category)> Ranges()
		{
			return new List<(int, string)>
			{
				(1001000,"Whoppers"),
				(1002000,"Burgers"),
				(1003000,"Salads (Not Used)"),
				(1004000,"Chicken & More"),
				(1005000,"Other Sandwiches (Not Used)"),
				(1006000,"King Jr Meals"),
				(1007000,"LTO AND PROMO"),
				(1008000,"Coupons"),
				(1009100,"Crew Meals"),
				(1009200,"Manager Meals"),
				(1013000,"Sides"),
				(1014000,"Desserts"),
				(2101000,"Value Size Beverages (Not Used)"),
				(2102000,"Small Size Beverages"),
				(2103000,"Medium Size Beverages"),
				(2104000,"Large Size Beverages"),
				(2106000,"Kids Size Beverages (Not Used)"),
				(2200000,"Hot Beverages"),
				(9000000,"Condiments"),
				(9251000,"Add’s"),
				(9252000,"No’s")
			};
		}

		public MenuGenerator(OHEICSService service, MrDRSSPService mrdService)
		{
			_mrdService = mrdService;
			_service = service;
		}

		public async Task<MrDMenu> GenerateMrDMenu(string storeId, bool uploadMenu)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);
			var categories = menu.Value.Categories.ToList();
			var symphonyProducts = new List<Product>();
			categories.ForEach(x => symphonyProducts.AddRange(GetProductsOnly(x))); // will need to filter the unused categories
			var mrdMenu = GenerateMrDmenu(symphonyProducts, true);
			System.IO.File.WriteAllText("mrdmenu.txt", JsonConvert.SerializeObject(mrdMenu, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
			if (uploadMenu)
				Console.WriteLine(await _mrdService.UploadMenu(mrdMenu).ConfigureAwait(false));
			return mrdMenu;
		}

		public async Task<MrDMenu> GetAllNegativePricedItems(string storeId)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);
			var categories = menu.Value.Categories.ToList();
			var symphonyProducts = new List<Product>();
			categories.ForEach(x => symphonyProducts.AddRange(GetProductsOnly(x)));
			var mrdMenu = GenerateMrDmenu(symphonyProducts, true);
			var items = new Dictionary<int, (string name, float price)>();
			foreach (var option in mrdMenu.options)
			{
				foreach (var item in option.items)
				{
					if (item.price < 0)
						items.Add(item.id, (item.name, item.price));
				}
			}
			foreach (var section in mrdMenu.sections)
			{
				foreach (var item in section.items)
				{
					foreach (var variant in item.variants)
					{
						if (variant.price < 0)
							items.Add(variant.id, (variant.name, variant.price));
					}
				}
			}
			using var writer = System.IO.File.CreateText("negativeitems.txt");
			foreach (var item in items)
			{
				writer.WriteLine($"{item.Key}, {item.Value.name}: {item.Value.price}");
			}
			return mrdMenu;
		}

		public async Task GetSymphonyMenuItems(string storeId)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);
			var categories = menu.Value.Categories.ToList();

			var symphonyProducts = new List<Product>();
			categories.ForEach(x => symphonyProducts.AddRange(GetProductsOnly(x)));

			using var writer = System.IO.File.CreateText("newmenu.txt");

			await WriteEntiremenu(writer, symphonyProducts, true);
		}

		public async Task GetMissingSymphonyItems(string storeId)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);
			var categories = menu.Value.Categories.ToList();

			var symphonyProducts = new List<Product>();
			categories.ForEach(x => symphonyProducts.AddRange(GetNonObjNumberProductsOnly(x)));

			using var writer = System.IO.File.CreateText("newmenu.txt");

			await WriteMissingObjNumberItems(writer, symphonyProducts);
		}

		public async Task GetModifiersOnly(string storeId)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);
			var categories = menu.Value.Categories.ToList();

			var symphonyProducts = new List<Product>();
			categories.ForEach(x => symphonyProducts.AddRange(GetProductsOnly(x)));

			using var writer = System.IO.File.CreateText("newmenu.txt");
			await WriteModifiersOnly(writer, symphonyProducts);
		}

		public async Task GetOHEICSMenu(string storeId)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);

			using var writer = System.IO.File.CreateText("oheicsmenu.json");
			await writer.WriteAsync(JsonConvert.SerializeObject(menu.Value)).ConfigureAwait(false);
		}

		private MrDMenu GenerateMrDmenu(List<Product> symphonyProducts, bool includeModifiers)
		{
			var mrdMenu = new MrDMenu
			{
				name = "Our new menu",
				menu_type = "Testing"
			};
			foreach (var range in Ranges().Select((value, i) => new { i, value }))
			{
				if (range.value.category.Contains("Not Used"))
				{
					// these might need to be excluded, to be confirmed
				}
				var section = new Section { name = range.value.category, id = range.value.id };
				Func<Product, bool> f = x => x.ObjectNumber < Ranges().ElementAt(range.i + 1).id && x.ObjectNumber >= range.value.id;
				if (range.i + 1 == Ranges().Count)
				{
					f = x => x.ObjectNumber >= range.value.id;
				}
				var productType = symphonyProducts.Where(f);
				var alacarteProducts = productType.Where(x => x.ObjectNumber % 2 != 0);
				if (!alacarteProducts.Any())
					continue;
				foreach (var alacarteProduct in alacarteProducts.OrderBy(x => x.ObjectNumber))
				{
					if (!alacarteProduct.IsVisible)
						continue;
					var item = new Item2 { name = alacarteProduct.Title, };
					var id = Convert.ToInt32(alacarteProduct.ProductId);
					var variant = new Variant { name = $"{alacarteProduct.Title}", id = id, price = (float)alacarteProduct.Price }; // confirm this, drink can be here as well
					item.variants.Add(variant);
					foreach (var related in alacarteProduct.RelatedProducts)
					{
						if (includeModifiers)
							AddModifiers(related, ref variant, "", ref mrdMenu);
					}
					var associatedMeals = productType.Where(x => x.ProductId != alacarteProduct.ProductId && x.Title.Contains("Meal") && x.Title.Remove(x.Title.IndexOf("Meal")).Trim() == alacarteProduct.Title.Trim());
					foreach (var meal in associatedMeals)
					{
						var mealId = Convert.ToInt32(meal.ProductId);
						var mealVariant = new Variant { name = meal.Title, id = mealId, price = (float)meal.Price };
						item.variants.Add(mealVariant);
						optionsIndex = 0;
						foreach (var related in meal.RelatedProducts)
						{
							if (includeModifiers)
								AddModifiers(related, ref mealVariant, "", ref mrdMenu, mealSide: true);
							optionsIndex++;
						}
						optionsIndex = 99;
					}
					section.items.Add(item);
				}
				mrdMenu.sections.Add(section);
			}
			return mrdMenu;
		}

		private bool AddModifiers(Product product, ref Variant variant, string currentIds, ref MrDMenu menu, Product parent = null, bool next = false, bool mealSide = false)
		{
			bool moveToNext = next;
			if (!moveToNext && IsFinalRelatedCategory(parent, product))
			{
				variant.options.Add(new Option1 { id = Convert.ToInt32(parent.ProductId), name = parent.Title });
				AddToModifierGroup(ref menu, parent, mealSide);
				moveToNext = true;
			}
			if (!moveToNext)
			{
				foreach (var related in product.RelatedProducts)
				{
					moveToNext = AddModifiers(related, ref variant, currentIds, ref menu, product, moveToNext, mealSide);
				}
				moveToNext = false;
			}
			return moveToNext;
		}

		private void AddToModifierGroup(ref MrDMenu menu, Product product, bool mealSide)
		{
			if (menu.options.Any(x => x.id == Convert.ToInt32(product.ProductId)))
				return;
			var option = new Option
			{
				id = Convert.ToInt32(product.ProductId),
				name = product.Title,
				label = product.Description,
				minimum_select = mealSide ? 1 : 0,
				maximum_select = mealSide ? 1 : 99,
				orderindex = optionsIndex
			};
			foreach (var related in product.RelatedProducts)
			{
				option.items.Add(new Item(option)
				{
					id = Convert.ToInt32(related.ProductId),
					name = related.Title,
					_default = related.IsDefault,
					fullPrice = (float)related.Price
				});
			}
			menu.options.Add(option);
		}

		private static bool IsFinalRelatedCategory(Product parentProduct, Product currentProduct)
		{
			if (parentProduct != null && !currentProduct.RelatedProducts.Any() && parentProduct.RelatedProducts.Any())
				return true;
			return false;
		}

		private static async Task WriteMissingObjNumberItems(StreamWriter writer, List<Product> symphonyProducts)
		{
			var productType = new List<Product>();
			var alacarteProducts = symphonyProducts.Where(x => x.ObjectNumber == 0);
			foreach (var alacarteProduct in alacarteProducts.OrderBy(x => x.ObjectNumber))
			{
				writer.WriteLine($"\t{alacarteProduct.Title}");
				writer.WriteLine($"\t\t{alacarteProduct.Title} - {alacarteProduct.ObjectNumber} - {alacarteProduct.ProductId}");
				foreach (var related in alacarteProduct.RelatedProducts)
				{
					//await WriteRelatedProducts(related, writer, 2, "").ConfigureAwait(false);
				}
				var associatedMeals = productType.Where(x => x.ProductId != alacarteProduct.ProductId && x.Title.Contains("Meal") && x.Title.Remove(x.Title.IndexOf("Meal")).Trim() == alacarteProduct.Title.Trim());
				foreach (var meal in associatedMeals)
				{
					writer.WriteLine($"\t\t{meal.Title} - {meal.ObjectNumber} - {meal.ProductId}");

					foreach (var related in meal.RelatedProducts)
					{
						//await WriteRelatedProducts(related, writer, 2, "").ConfigureAwait(false);
					}
				}
			}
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

		private async Task WriteModifiersOnly(StreamWriter writer, List<Product> symphonyProducts)
		{
			foreach (var range in Ranges().Select((value, i) => new { i, value }))
			{
				Func<Product, bool> f = x => x.ObjectNumber < Ranges().ElementAt(range.i + 1).id && x.ObjectNumber >= range.value.id;
				if (range.i + 1 == Ranges().Count)
				{
					f = x => x.ObjectNumber >= range.value.id;
				}
				var productType = symphonyProducts.Where(f);
				var alacarteProducts = productType.Where(x => x.ObjectNumber % 2 != 0);
				foreach (var alacarteProduct in alacarteProducts)
				{
					foreach (var related in alacarteProduct.RelatedProducts)
					{
						await WriteModifier(related, writer, 0, "").ConfigureAwait(false);
					}
					var associatedMeals = productType.Where(x => x.ProductId != alacarteProduct.ProductId && x.Title.Contains("Meal") && x.Title.Remove(x.Title.IndexOf("Meal")).Trim() == alacarteProduct.Title.Trim());
					foreach (var meal in associatedMeals)
					{
						foreach (var related in meal.RelatedProducts)
						{
							await WriteModifier(related, writer, 0, "").ConfigureAwait(false);
						}
					}
				}
			}
		}

		private static bool IsModifier(Product product)
		{
			return !product.RelatedProducts.Any();
		}

		private static bool IsModifierCategory(Product product)
		{
			return product.RelatedProducts.Any();
		}

		private async Task WriteModifier(Product product, StreamWriter writer, int indent, string currentIds)
		{
			indent++;
			for (int i = 0; i < indent; i++)
			{
				//writer.Write("\t");
			}
			var objNum = product.ProductKeyValuePairList.Where(x => x.key == "MenuItemNum" || x.key == "MenuObjectNumber").FirstOrDefault()?.value;
			if (IsModifier(product) && !condimentIds.Contains(product.ProductId))
			{
				await writer.WriteLineAsync($"\tModifier: {product.Title}-{product.ProductId}").ConfigureAwait(false);
				condimentIds.Add(product.ProductId);
			}
			else if (IsModifierCategory(product) && !condimentCategoryIds.Contains(product.ProductId))
			{
				//await writer.WriteLineAsync($"Modifier Category: {product.Title}-{product.ProductId}").ConfigureAwait(false);
				//condimentCategoryIds.Add(product.ProductId);
			}
			else
			{
				//if(IsModifierCategory(product))
				//await writer.WriteLineAsync($"\t\tRelated Modifier: {product.Title}-{product.ProductId}").ConfigureAwait(false);
				//return;
			}

			foreach (var related in product.RelatedProducts)
			{
				await WriteModifier(related, writer, indent, currentIds);
			}
		}

		private List<Product> GetNonObjNumberProductsOnly(Category category)
		{
			var prods = new List<Product>();
			if (category.Categories.Any())
			{
				category.Categories.ToList().ForEach(x => prods.AddRange(GetNonObjNumberProductsOnly(x)));
			}

			var products = category.Products.Where(x => x.ProductKeyValuePairList.Where(x => x.key == "MenuItemNum" || x.key == "MenuObjectNumber").FirstOrDefault() == null);
			if (products.Any())
			{
				prods.AddRange(products);
				return prods;
			}
			return prods;
		}
	}
}
