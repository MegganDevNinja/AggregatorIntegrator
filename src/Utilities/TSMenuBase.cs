using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.Extensions.Logging;
using PoS;
using PoS.TransactionServices.DTO;
using Utilities.Services;
using static Utilities.Enums;
using Section = PoS.TransactionServices.DTO.Section;

namespace Utilities
{
	public abstract class TSMenuBase
	{
		private readonly IMenuBuilder _menuBuilder;
		private readonly ILogger<TSMenuBase> _logger;
		protected readonly TransactionService _transactionService;
		public string MenuName = $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()}";

		public TSMenuBase(ILogger<TSMenuBase> logger, TransactionService transactionService, IMenuBuilder menuBuilder) 
		{
			_logger = logger;
			_transactionService = transactionService;
			_menuBuilder = menuBuilder;
		}


		public async Task<TSMenu> BuildMenuAsync(string locRef, string rvcRef)
		{
			var tsMenu = await _menuBuilder.GetMenuFromTS(locRef, rvcRef);
			
			if (tsMenu.IsFailure)
			{
				_logger.LogError($"Failed to retrieve menu for store {locRef}: {tsMenu.Error}");
				return new TSMenu();
			}

			return tsMenu.Value
			.PopulateMenuSections()
			.MapMenuItemsToMenuSections()
			.PopulateComboMeals()
			.Build();
		}

		public ILookup<string, MealItem> GetMenuSectionItems(TSMenu tsMenu, Section section)
		{
			var items = GetSectionItems(tsMenu, section);

			var sectionItems = Enumerable.Empty<MealItem>().ToLookup(m => m.Name);

			switch (section.StrippedTitle.DehumanizeTo<MenuSections>())
			{
				case MenuSections.FamilyMeals:
				case MenuSections.KidsJuniorMeals:
				case MenuSections.KingValueMeals:
					sectionItems = GetItems(items.Where(meal => meal.UnconventionalMeals.Any())
						.Select(meal => meal).ToList());
					break;
				default:
					sectionItems = GetItems(items.ToList());
					break;
			}

			return sectionItems;
		}

		private ILookup<string, MealItem> GetItems(List<ComboMeals> sectionMeals)
		{
			return sectionMeals.Any(item => item.Beverages.Any())
				? sectionMeals
					.SelectMany(x => x.Beverages)
					.ToLookup(item => TSConstants.BeverageExclusions.Replace(item.Name, "").Trim(), item => (MealItem)item)
				: sectionMeals
					.Select(meal => meal)
					.ToLookup(item => TSConstants.SideGroups.FirstOrDefault(sideGroup => item.Name.Contains(sideGroup)) ?? item.Name, item => (MealItem)item);
		}



		private static IEnumerable<ComboMeals> GetSectionItems(TSMenu tsMenu, Section section)
		{
			var beverageList = new List<Drinks>();
			return section.StrippedTitle == MenuSections.SidesAndDips.Humanize()
				? tsMenu.ComboMeals.Where(meal => section.SectionItems.Any(item => item.ItemName == meal.Name))
				.Concat(tsMenu.OutlierProducts.Where(x => section.SectionItems.Any(y => y.MenuItemId == x.ALaCarte.MenuItemId))
					.Select(product => new ComboMeals
					{
						Name = product.Name,
						SectionTitle = section.Title,
						ALaCarte = product
					}))
				: section.StrippedTitle == MenuSections.Beverages.Humanize() || section.StrippedTitle == MenuSections.Shakes.Humanize()
				? tsMenu.Beverages.Where(beverage => section.SectionItems.Any(item => item.ItemName == beverage.Name))
				.Select(beverage =>
					new ComboMeals
					{
						Beverages = new List<Drinks> { beverage }
					})
				: tsMenu.ComboMeals.Where(meal => section.SectionItems.Any(item => item.ItemName == meal.Name));
		}

		private ILookup<string, ComboMeals> BuildStandardMeals(List<ComboMeals> sectionMeals)
		{
			var meals = sectionMeals
					.Select(meal => new
					{
						Name = meal.Name,
						Meal = meal
					})
					.ToLookup(x => x.Name, x => x.Meal );

			return meals;
		}

	}


}
