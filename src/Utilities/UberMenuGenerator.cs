using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PoS;
using PoS.OHEICS.Order;
using UberEats;
using UberEats.Menu;

namespace Utilities
{
	internal class UberMenuGenerator : MenuBase
	{
		private readonly UberEatsService _uberService;
		private string _imageBaseUrl;

		public UberMenuGenerator(ILogger<UberMenuGenerator> logger, OHEICSService service, UberEatsService uberService) : base(logger,service)
		{
			_uberService = uberService;
		}

		public async Task<UberEatsMenu> GenerateUberMenu(string storeId, bool uploadMenu,string imageBaseUrl)
		{
			_imageBaseUrl = imageBaseUrl;
			//var symphonyProducts = await GetMenuForAggregator("1547").ConfigureAwait(false);
			//var uberEatsMenu = GetUberMenu(symphonyProducts, true);
			//System.IO.File.WriteAllText("ubereatsmenu.txt", JsonConvert.SerializeObject(uberEatsMenu, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
			//if (uploadMenu)
			//	Console.WriteLine(await _uberService.UploadMenu(uberEatsMenu, storeId).ConfigureAwait(false));
			//return uberEatsMenu;
			throw new NotImplementedException();
		}

		private UberEatsMenu GetUberMenu(List<Product> symphonyProducts, bool includeModifiers)
		{
			var uberMenu = new UberEatsMenu();
			var menus = new UberEats.Menu.Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", "our menu" } } },
				id = "ourmenu",
				service_availability = new List<Service_Availability>
				{
					{ new Service_Availability{ day_of_week = "monday", time_periods = new List<Time_Periods> { new Time_Periods { end_time = "23:59", start_time="00:00" } }} },
					{ new Service_Availability{ day_of_week = "tuesday", time_periods = new List<Time_Periods> { new Time_Periods { end_time = "23:59", start_time="00:00" } }} },
					{ new Service_Availability{ day_of_week = "wednesday", time_periods = new List<Time_Periods> { new Time_Periods { end_time = "23:59", start_time="00:00" } }} },
					{ new Service_Availability{ day_of_week = "thursday", time_periods = new List<Time_Periods> { new Time_Periods { end_time = "23:59", start_time="00:00" } }} },
					{ new Service_Availability{ day_of_week = "friday", time_periods = new List<Time_Periods> { new Time_Periods { end_time = "23:59", start_time="00:00" } }} },
					{ new Service_Availability{ day_of_week = "saturday", time_periods = new List<Time_Periods> { new Time_Periods { end_time = "23:59", start_time="00:00" } }} },
					{ new Service_Availability{ day_of_week = "sunday", time_periods = new List<Time_Periods> { new Time_Periods { end_time = "23:59", start_time="00:00" } }} }
				}
			};

			//foreach (var range in Ranges().Select((value, i) => new { i, value }))
			//{
			//	var category = new UberEats.Menu.Category
			//	{
			//		id = range.value.id.ToString(),
			//		title = new Title
			//		{
			//			translations = new Dictionary<string, string> { { "en_us", range.value.category } }
			//		}
			//	};
			//	Func<Product, bool> f = x => x.ObjectNumber < Ranges().ElementAt(range.i + 1).id && x.ObjectNumber >= range.value.id;
			//	if (range.i + 1 == Ranges().Count)
			//	{
			//		f = x => x.ObjectNumber >= range.value.id;
			//	}
			//	var productType = symphonyProducts.Where(f);
			//	var alacarteProducts = productType.Where(x => x.ObjectNumber % 2 != 0);
			//	if (!alacarteProducts.Any())
			//		continue;
			//	foreach (var alacarteProduct in alacarteProducts.OrderBy(x => x.ObjectNumber))
			//	{
			//		if (!alacarteProduct.IsVisible || alacarteProduct.Title.ToLower().Contains("meal"))
			//			continue;

			//		var associatedMeals = productType.Where(x => x.ProductId != alacarteProduct.ProductId && x.Title.Contains("Meal") && x.Title.Remove(x.Title.IndexOf("Meal")).Trim() == alacarteProduct.Title.Trim());
			//		associatedMeals = associatedMeals.Append(alacarteProduct);

			//		var mealgroup = new Modifier_Groups
			//		{
			//			id = $"{alacarteProduct.ProductId}meals",
			//			title = new Title { translations = new Dictionary<string, string> { { "en_us", "select meal" } } },
			//			modifier_options = new List<Modifier_Options>(),
			//			quantity_info = new Quantity_Info1
			//			{
			//				quantity = new Quantity1
			//				{
			//					max_permitted = 1,
			//					min_permitted = 1
			//				}
			//			}
			//		};

			//		foreach (var meal in associatedMeals)
			//		{
			//			if (!mealgroup.modifier_options.Any(x => x.id == meal.ProductId))
			//				mealgroup.modifier_options.Add(new Modifier_Options
			//				{
			//					id = meal.ProductId,
			//					type = "MODIFIER_GROUP"
			//				});
			//			if (!uberMenu.items.Any(x => x.id == meal.ProductId))
			//				uberMenu.items.Add(new Item
			//				{
			//					id = meal.ProductId,
			//					title = new Title { translations = new Dictionary<string, string> { { "en_us", meal.Title } } },
			//					price_info = new Price_Info { price = (int)(meal.Price * 100) },
			//					image_url = $"{_imageBaseUrl}/{meal.ProductId}.jpg"

			//				});
			//		}

			//		var item = new Item
			//		{
			//			id = alacarteProduct.ProductId,
			//			title = new Title
			//			{
			//				translations = new Dictionary<string, string> { { "en_us", alacarteProduct.Title } }
			//			},
			//			description = new Description { translations = new Dictionary<string, string> { { "en_us", alacarteProduct.Description } } },
			//			price_info = new Price_Info { price = (int)(alacarteProduct.Price * 100) },
			//			image_url = $"{_imageBaseUrl}/{alacarteProduct.ProductId}.jpg"


			//		};

			//		AddAllItems(alacarteProduct, ref item, ref uberMenu, null);

			//		item.modifier_group_ids.ids.Add(mealgroup.id);

			//		if (!uberMenu.modifier_groups.Any(x => x.id == mealgroup.id))
			//			uberMenu.modifier_groups.Add(mealgroup);

			//		if (!uberMenu.items.Any(x => x.id == item.id))
			//			uberMenu.items.Add(item);
			//		category.entities.Add(new Entity { id = item.id });
			//	}
			//	uberMenu.categories.Add(category);
			//	menus.category_ids.Add(category.id);
			//}
			uberMenu.menus.Add(menus);

			return uberMenu;
		}

		private void AddAllItems(Product product, ref Item item, ref UberEatsMenu uberMenu, Product parent)
		{
			foreach (var related in product.RelatedProducts)
			{
				AddAllItems(related, ref item, ref uberMenu, product);
				var opts = new List<Modifier_Options>();
				if (IsModifierGroup(related))
				{
					item.modifier_group_ids.ids.Add(related.ProductId);

					if (!uberMenu.modifier_groups.Any(x => x.id == related.ProductId))
					{
						uberMenu.modifier_groups.Add(new Modifier_Groups
						{
							id = related.ProductId,
							title = new Title { translations = new Dictionary<string, string> { { "en_us", related.Title } } },
							modifier_options = related.RelatedProducts.Select(x => new Modifier_Options { id = x.ProductId }).ToList()
						});
					}
				}
			}
			if (!product.RelatedProducts.Any() && !product.Title.Contains("Build No"))//reached end of menu relations
			{
				if (!uberMenu.items.Any(x => x.id == product.ProductId))
				{
					uberMenu.items.Add(new Item
					{
						id = product.ProductId,
						title = new Title { translations = new Dictionary<string, string> { { "en_us", product.Title } } },
						price_info = new Price_Info { price = (int)(product.Price * 100) },
						image_url = $"{_imageBaseUrl}/{product.ProductId}.jpg"
					});
				}
			}
		}

		protected bool IsModifierGroup(Product product)
		{
			foreach (var prod in product.RelatedProducts)
			{
				if (prod.RelatedProducts.Any())
					return false;
			}
			return product.RelatedProducts.Any();
		}

		private bool IsItem(Product product)
		{
			foreach (var prod in product.RelatedProducts)
			{
				if (prod.RelatedProducts.Any())
					return false;
			}
			return product.RelatedProducts.Any();
		}

		private void AddUberSubModifiers(Product related, ref Item item, ref UberEatsMenu uberMenu)
		{
			if (!uberMenu.modifier_groups.Any(x => x.id == related.ProductId))
			{
				uberMenu.modifier_groups.Add(new Modifier_Groups
				{
					id = related.ProductId,
					title = new Title
					{
						translations = new Dictionary<string, string> { { "en_us", related.Title } }
					}
				});
				return;
			}
			foreach (var product in related.RelatedProducts)
			{
				AddUberSubModifiers(product, ref item, ref uberMenu);
			}
			if (!uberMenu.items.Any(x => x.id == related.ProductId))
				uberMenu.items.Add(new UberEats.Menu.Item
				{
					id = related.ProductId,
					title = new Title { translations = new Dictionary<string, string> { { "en_us", related.Title } } },
					price_info = new Price_Info { price = (int)(related.Price * 100) },
					image_url = $"{_imageBaseUrl}/{related.ProductId}.jpg"
				});
		}
	}
}
