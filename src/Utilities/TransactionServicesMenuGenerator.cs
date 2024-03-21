using System.Linq;
using Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Persistence;
using PoS;
using PoS.OHEICS.Order;
using PoS.TransactionServices.DTO;
using TransactionServices;
using UberEats;
using UberEats.Menu;
using static Utilities.Enums;

namespace Utilities
{
	public class TransactionServicesMenuGenerator : TSMenuBase
	{
		private readonly UberService _uberService;
		private readonly BlobStorageClient _blobStorageClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly TransactionService _service;
		private readonly Repository _repository;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		public TransactionServicesMenuGenerator(ILogger<TransactionServicesMenuGenerator> logger, OHEICSService service, TransactionService transactionService, UberService uberService, BlobStorageClient blobStorageClient, IOptions<MenuGenerationSettings> menuGenerationSettings, Repository repository) : base(logger, transactionService, menuGenerationSettings)
		{
			_uberService = uberService;
			_blobStorageClient = blobStorageClient;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
			_repository = repository;
		}

		public async Task MenuGenerator()
		{
			var signIn = new SignInHostedService(_service);
			await signIn.StartAsync(CancellationToken.None);

			var tsMenu = await GetTransactionServicesMenu();

			var menu = PopulateUberEatsMenu(tsMenu.Value);
			menu.menus.ForEach(y => y.service_availability = new List<Service_Availability>
			{
				new Service_Availability
				{
					day_of_week = "monday",
					time_periods = new List<Time_Periods>
					{
						new Time_Periods
						{
							start_time = "08:00",
							end_time = "22:00"
						}
					}
				}
			});
			var uploadMenu = await _uberService.UploadMenu(menu, "70e02b77-a8a0-4827-8c2f-2bc4eb964680");

			if (uploadMenu.IsSuccess)
				Console.WriteLine("Uber menu uploaded");

		}

		private UberEatsMenu PopulateUberEatsMenu(TSMenu tsMenu)
		{
			var uberMenu = new UberEatsMenu()
			{
				display_options = new Display_Options()
				{
					disable_item_instructions = true
				}
			};

			var menu = new UberEats.Menu.Menu
			{
				title = new Title { translations = new Dictionary<string, string> { { "en_us", $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()} - A" } } },
				id = "burgerKingMenu"
			};

			uberMenu.menus.Add(menu);
			var categories = new List<UberEats.Menu.Category>();
			
			foreach (var section in tsMenu.Section)
			{
				var entities = new List<UberEats.Menu.Entity>();
				
				var groupedComboMeals = tsMenu.ComboMeals
						.Where(x => section.ItemNames.Contains(x.Name) && !x.FamilyCombos.Any())
						.SelectMany(x => new[] { x.ALaCarte, x.MediumMeal, x.LargeMeal },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);

				var groupedFamilyComboMeals = tsMenu.ComboMeals
						.Where(x => section.ItemNames.Select(x => x.ToLower()).Contains(x.Name.ToLower()) && x.FamilyCombos.Any())
						.SelectMany(x => new[] {x.FamilyCombos },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);

				foreach (var meal in groupedComboMeals)
				{
					var mainItem = CreateMainItem(meal);
					var variants = CreateVariants(meal, mainItem);
					entities.Add(mainItem.AsEntity());
					uberMenu.items.Add(mainItem);
				}
				foreach (var meal in groupedFamilyComboMeals)
				{
					var mainItem = CreateFamilyMainItem(meal);
					//var variants = CreateVariants(meal, mainItem);
					entities.Add(mainItem.AsEntity());
					uberMenu.items.Add(mainItem);
				}
				categories.Add(new UberEats.Menu.Category
				{
					id = _uniqueNumberGenerator.Next().ToString(),
					title = new Title().CreateTitle(section.Title),
					entities = entities
				});
			}
			menu.category_ids.AddRange(categories.Select(x => x.id));
			uberMenu.categories.AddRange(categories);
			return uberMenu;
		}

		private Item CreateMainItem(IGrouping<string, Meal> meal)
		{
			return new Item
			{
				id = meal.Key,
				title = new Title().CreateTitle(meal.Key),
				//description = new Description().CreateDescription(meal.OrderBy(x => x.Description.Length).Last().Description),
				//image_url = CreateImageUrl(FindMatchingFileName(productGroup, fileNames)),
				//external_data = productGroup.Where(x => x.Title.Contains(Constants.Medium)).Select(x => x.ProductId).FirstOrDefault(),
				price_info = new Price_Info
				{
					price = (int)Math.Truncate(MainItemPricing(meal))
				}
			};
		}

		private Item CreateFamilyMainItem(IGrouping<string, List<ComboGroups>> meal)
		{
			return new Item
			{
				id = meal.Key,
				title = new Title().CreateTitle(meal.Key),
				//description = new Description().CreateDescription(meal.OrderBy(x => x.Description.Length).Last().Description),
				//image_url = CreateImageUrl(FindMatchingFileName(productGroup, fileNames)),
				//external_data = productGroup.Where(x => x.Title.Contains(Constants.Medium)).Select(x => x.ProductId).FirstOrDefault(),
				price_info = new Price_Info
				{
					//price = (int)Math.Truncate(MainItemPricing(meal))
				}
			};
		}

		public double MainItemPricing(IGrouping<string, Meal> meal)
		{
			var burger = meal.Where(x => x.Name == "Medium Meal").SelectMany(x => x.ALaCarte.Prices.Select(x => x.Price)).Sum();
			var sides = meal.Where(x => x.Name == "Medium Meal").SelectMany(x => x.Sides.SelectMany(x => x.Prices.Where(x => x.PricingTier == 4).Select(x => x.Price))).Sum();
			var drinks = meal.Where(x => x.Name == "Medium Meal").SelectMany(x => x.Drinks.SelectMany(x => x.Prices.Where(x => x.PricingTier == 4).Select(x => x.Price))).Sum();
			return (double)burger + (double)sides + (double)drinks;
		}

		private IEnumerable<Variant> CreateVariants(IGrouping<string, Meal> mainMenuItem, Item meal)
		{
			var variants = new List<Variant>();
			foreach (var variation in mainMenuItem)
			{
				variants.Add(CreateVariant(variation, meal));
			}

			return variants;
		}

		private Variant CreateVariant(Meal meal, Item mainMealItem)
		{
			return new Variant();
		}
	}
}
