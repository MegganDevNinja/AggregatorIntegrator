using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;

		public UberMenuGenerator(ILogger<UberMenuGenerator> logger, OHEICSService service, UberEatsService uberService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, service)
		{
			_uberService = uberService;
			_blobStorageClient = blobStorageClient;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		public async Task CreateUberEatsMenu(string storeId, string imageBaseUrl)
		{
			//loop through all stores
			var menu = await GenerateUberEatsMenu(storeId, imageBaseUrl, OrderAggregator.UberEats);
			await _uberService.UploadMenu(menu, "70e02b77-a8a0-4827-8c2f-2bc4eb964680");
		}

		public async Task<UberEatsMenu> GenerateUberEatsMenu(string storeId, string imageBaseUrl, OrderAggregator orderAggregator)
		{	
			var menuItems = await MenuItems(storeId,
											orderAggregator,
											(p) =>
											true);

			var availableImageFiles = await _blobStorageClient.FileNames().ToListAsync();

			return PopulateUberEatsMenu(menuItems.Value, availableImageFiles);
		}

		private UberEatsMenu PopulateUberEatsMenu(IEnumerable<IGrouping<string, Product>> products, List<string> availableImageFiles)
		{
			var uberMenu = new UberEatsMenu();
			var menus = new UberEats.Menu.Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()}" } } },
				id = "burgerKingMenu",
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
