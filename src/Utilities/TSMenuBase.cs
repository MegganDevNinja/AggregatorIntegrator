using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;
using PoS.TransactionServices.DTO;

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
										MenuItemName = menu.Value.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString())?.name?.FirstOrDefault().Value ?? "",
										Count = menuItem.count,
										Prices = menuItem.prices.Select(price =>
											new Prices
											{
												Price = price.price,
												PricingTier = price.priceSequence
											}),

										CondimentsGroups = new CondimentsGroups
										{
											Condiments = menu.Value.menuItems?.FirstOrDefault(x => x.menuItemId == menuItem.menuItemRef.ToString()).definitions?.FirstOrDefault()?.condimentGroupRules?.Select(x =>
											new Condiments
											{
												CondimentGroupRefId = x?.condimentGroupRef,
												CondimentRefItems = menu.Value.condimentGroups
																	.Where(cg => cg.condimentGroupId == x.condimentGroupRef)
																	.SelectMany(cg => cg.condimentItemRefs
																	.Select(cir =>
																	{
																		var ci = menu.Value.condimentItems.FirstOrDefault(ci => ci.condimentId == cir);
																		return new CondimentRefItems
																		{
																			Name = ci.name.FirstOrDefault().Value,
																			Prices = ci.definitions.FirstOrDefault().prices.Select(price => 
																			new Prices
																			{
																				Price = price.price,
																				PricingTier = price.priceSequence
																			}) ?? new List<Prices>()
																		};
																	})) ?? new List<CondimentRefItems>()
											}).ToList() ?? new List<Condiments>()
										},
									}).ToList()
								})
							}) ;
						});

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
