using Common;
using Microsoft.Extensions.Logging;
using PoS;
using CSharpFunctionalExtensions;
using PoS.TransactionServices.Menus;
using Microsoft.Extensions.Options;
using PoS.TransactionServices.DTO;
using System.Security.Cryptography.X509Certificates;
using static PoS.TransactionServices.Menus.MenuSummariesResponse;
using PnP.Framework.Entities;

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
										MenuItemName = menu.Value.menuItems.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.name.FirstOrDefault().Value,
										Count = menuItem.count,
										Prices = menuItem.prices.Select(price =>
											new Prices
											{
												Price = price.price,
												PricingTier = price.priceSequence
											}).ToList(),
									
										CondimentsGroups = new CondimentsGroups { 
											Condiments = menu.Value.menuItems.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString()).definitions?.FirstOrDefault()?.condimentGroupRules?.Select(x => 
											new Condiments {
												CondimentGroupRefId = x?.condimentGroupRef,
												CondimentRefItems = new List<CondimentRefItems>
												{
													menu.Value.condimentGroups.Where(y => x.condimentGroupRef == y.condimentGroupId).Select(x => new CondimentRefItems
													{
														Name = x.name.FirstOrDefault().Value,
														CondimentItems = x.condimentItemRefs.Select(c =>
														{
															new PoS.TransactionServices.DTO.CondimentItem
															{
																Name = menu.Value.condimentItems.FirstOrDefault(ci => ci.condimentId == c).name.FirstOrDefault().Value
															}
														})

													}).ToList()
												}
											}).ToList()
										},
									}).ToList()
								}).ToList()
							});
						});


			var test = menu.Value.menuItems
				.Join(tsMenu.ComboMeals.SelectMany(x => x.ComboGroups.SelectMany(x => x.ComboMealItems)),
				menuItem => menuItem.menuItemId,
				mealItem => mealItem.MenuRefId.ToString(),
				(menuItem, mealItem) => menuItem).DistinctBy(x => x.name.FirstOrDefault().Value);


			foreach (var item in test)
			{
				foreach (var definition in item.definitions)
				{
					var meal = new Meal
					{
						Name = item.name.FirstOrDefault().Value,
						Description = definition.consumerAdvisoryText.FirstOrDefault().Value,
						Price = new Prices
						{
							Price = definition.prices.Select(x => x.price).FirstOrDefault(),
							PricingTier = definition.prices.Select(x => x.priceSequence).FirstOrDefault()
						},
						//Condiments = new Condiments
						//{
						//	CondimentRefId = definition.condimentGroupRules.Select(x => x.condimentGroupRef).ToList()
						//}
					};
				}
			}

			foreach (var section in tsMenu.Section)
			{
				var groupedComboMeals = tsMenu.ComboMeals
						.SelectMany(cm => cm.ComboGroups.Select(cg => new { cm.Name, cg }))
						.Where(x => section.ItemNames.Contains(x.Name))
						.GroupBy(x => x.Name)
						.ToLookup(g => g.Key, g => g.Select(x => x.cg).ToList());


			}


			return Result.Success(tsMenu);
		}
	}
}
