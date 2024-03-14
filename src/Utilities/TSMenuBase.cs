using Common;
using Microsoft.Extensions.Logging;
using PoS;
using CSharpFunctionalExtensions;
using PoS.TransactionServices.Menus;
using Microsoft.Extensions.Options;
using PoS.TransactionServices.DTO;
using System.Security.Cryptography.X509Certificates;
using static PoS.TransactionServices.Menus.MenuSummariesResponse;

namespace Utilities
{
	public abstract class TSMenuBase
	{
		private static SemaphoreSlim menuSempahore = new SemaphoreSlim(1, 1);

		private readonly ILogger<TSMenuBase> _logger;
		protected readonly TransactionService _transactionService;
		//private static readonly ConcurrentDictionary<string, MenuRootCategory> _cachedMenu = new ConcurrentDictionary<string, MenuRootCategory>();

		private readonly MenuGenerationSettings _menuGenerationSettings;

		public TSMenuBase(ILogger<TSMenuBase> logger, TransactionService transactionService, IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_logger = logger;
			_transactionService = transactionService;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		protected async Task<Result<TSMenu>> GetTransactionServicesMenu()
		{
			var menuSummaries = await _transactionService.GetMenuSummaries();
			var menu = await _transactionService.GetMenu(menuSummaries.Value.items[0].menuId, menuSummaries.Value.items[0].orgShortName,
				menuSummaries.Value.items[0].locRef, menuSummaries.Value.items[0].rvcRef);



			var tsMenu = new TSMenu();

			menu.Value.menuItems
					.Select(x => new { tag = x.definitions.FirstOrDefault()?.tags?.FirstOrDefault(), name = x.name.FirstOrDefault().Value }) // Project the first tag
					.Where(tag => tag.tag != null)
					.GroupBy(x => x.tag)
					.ToList()
					.ForEach(item =>
					{
						tsMenu.Section.Add(new Section
						{
							Title = item.Key,
							ItemNames = item.Select(x => x.name).ToList()
						});
					});

			menu.Value.comboMeals
						.Select(x => new { Name = x.name, MenuItemRef = x.menuItemRef, ComboGroups = x.comboGroups })
						.ToList()
						.ForEach(meal =>
						{
							tsMenu.ComboMeals.Add(new ComboMeals
							{
								Name = meal.Name,
								ComboGroups = meal.ComboGroups.Select(comboGroup => new ComboGroups
								{
									Name = comboGroup.name,
									ComboMealItems = comboGroup.menuItems.Select(menuItem => new ComboMealItems
									{
										MenuRefId = menuItem.menuItemRef,
										Count = menuItem.count 
									}).ToList()
								}).ToList()
							});
						});

			//Don't think we need this
			var joinedData = tsMenu.Section
							.SelectMany(section => section.ItemNames, (section, itemName) => new { section, itemName })
							.Join(tsMenu.ComboMeals,
								  sectionItem => sectionItem.itemName,
								  comboMeal => comboMeal.Name,
								  (sectionItem, comboMeal) => new
								  {
									  SectionName = sectionItem.section.Title,
									  MealName = comboMeal.Name,
									  MealItems = comboMeal.ComboGroups
													.SelectMany(cg => cg.ComboMealItems) 
													.ToList()
								  })
							.ToList();


			//var result = menu.Value.menuItems
			//		.Join(
			//			tsMenu.ComboMeals.SelectMany(comboMeal =>
			//				comboMeal.ComboGroups.SelectMany(group => group.ComboMealItems)),
			//			menuItem => menuItem.menuItemId,
			//			comboMealItem => comboMealItem.MenuRefId,
			//			(menuItem, comboMealItem) => menuItem
			//		);




			return Result.Success(tsMenu);
		}
	}
}
