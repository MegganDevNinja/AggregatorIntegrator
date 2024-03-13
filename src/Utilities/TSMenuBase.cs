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

			var itemName = new List<string>();

			menu.Value.menuItems
					.Select(x => new { tag = x.definitions.FirstOrDefault()?.tags?.FirstOrDefault(), name = x.name.FirstOrDefault().Value }) // Project the first tag
					.Where(tag => tag != null) 
					.Distinct()
					.ToList()
					.ForEach(tag => {

						itemName.Add(tag.name);

						tsMenu.Section.Add(new Section
						{
							Title = tag.tag,
							ItemName = itemName

						});
					});

			return Result.Success(tsMenu);
		}
	}
}
