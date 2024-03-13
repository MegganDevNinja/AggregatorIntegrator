using Bolt.Menu;
using Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Persistence;
using PoS;
using PoS.TransactionServices.DTO;
using TransactionServices;
using UberEats;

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

			var menu = await GetTransactionServicesMenu();

			var tsMenu = new TSMenu
			{
				Section = new List<Section>()
			};

			foreach (var item in menu.Value.menuItems)
			{
				var tag = item.tags.FirstOrDefault();
				tsMenu.Section.Add(new Section { Title = tag});
			}
		}
	}
}
