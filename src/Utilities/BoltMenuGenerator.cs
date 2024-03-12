using Bolt;
using Bolt.Menu;
using Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;

namespace Utilities
{
	internal class BoltMenuGenerator : MenuBase
	{
		private readonly OHEICSService service;
		BoltService _boltService;
		private readonly MenuGenerationSettings _menuGenerationSettings;

		public BoltMenuGenerator(ILogger<BoltMenuGenerator> logger, OHEICSService service, TransactionService transactionService, BoltService boltService, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, service, transactionService, menuGenerationSettings)
		{
			this.service = service;
			_boltService = boltService;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		public async Task<BoltMenu> GenerateBoltMenu(string storeId, bool uploadMenu)
		{
			throw new NotImplementedException();
		}
	}
}
