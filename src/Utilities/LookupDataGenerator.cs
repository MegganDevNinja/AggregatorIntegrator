using System.Text;
using AggregatorIntegrator.Contracts;
using Azure.Storage.Blobs;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;

namespace Utilities
{
	public class LookupDataGenerator : MenuBase
	{
		private const string StoresFileName = "stores.csv";
		private const string ItemsFileName = "items.csv";
		private readonly Settings _settings;
		private readonly BlobContainerClient blobServiceClient;
		private readonly MenuGenerationSettings _menuGenerationSettings;

		public LookupDataGenerator(ILogger<LookupDataGenerator> logger,OHEICSService service, TransactionService transactionService, IOptions<Settings> options, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, service, transactionService, menuGenerationSettings)
		{
			_settings = options.Value;
			blobServiceClient = new BlobContainerClient(_settings.StorageConnectionString, "lookup");
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		public async Task RefreshLookupData()
		{
			var stringBuilder = new StringBuilder();

			List<(string storeName, int storeId)> stores = new List<(string storeName, int storeId)>();

			foreach (var aggregator in (OrderAggregator[])Enum.GetValues(typeof(OrderAggregator)))
			{
				var aggregatorStores = await _service.GetStores(aggregator);
				
				if (aggregatorStores.IsSuccess)
				{
					stores.AddRange(aggregatorStores.Value.Where(newStores => !stores.Any(existing => newStores.StoreId == existing.storeId))
						.Select(store => (store.StoreName, store.StoreId)));
				}
			}

			stringBuilder.AppendJoin(Environment.NewLine, stores.Select(x => $"{x.storeId},{x.storeName}"));

			await blobServiceClient.CreateIfNotExistsAsync().ConfigureAwait(false);
			await blobServiceClient.DeleteBlobIfExistsAsync(StoresFileName).ConfigureAwait(false);
			await blobServiceClient.UploadBlobAsync(StoresFileName, new BinaryData(stringBuilder.ToString())).ConfigureAwait(false);
		}

		public async Task RefreshItemLookupData(OrderAggregator orderAggregator,params string[] storeIds)
		{
			foreach (string storeId in storeIds)
			{
				await _service.GetMenu(storeId, orderAggregator).Tap((menu) => GetIds(menu));
			}

			menuItems = menuItems.OrderBy(x => x.Item1).ToList();

			var stringBuilder = new StringBuilder();
			stringBuilder.AppendJoin(Environment.NewLine, menuItems.Select(x => $"{x.Id},{x.Name}"));
			await blobServiceClient.CreateIfNotExistsAsync().ConfigureAwait(false);
			await blobServiceClient.DeleteBlobIfExistsAsync(ItemsFileName).ConfigureAwait(false);
			await blobServiceClient.UploadBlobAsync(ItemsFileName, new BinaryData(stringBuilder.ToString())).ConfigureAwait(false);
		}
	}
}
