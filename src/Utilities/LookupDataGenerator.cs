using System.Text;
using Azure.Storage.Blobs;
using Common;
using Microsoft.Extensions.Options;
using PoS;

namespace Utilities
{
	internal class LookupDataGenerator : UtilitiesBase
	{
		private const string StoresFileName = "stores.csv";
		private const string ItemsFileName = "items.csv";
		private readonly Settings _settings;
		private readonly OHEICSService _service;
		private readonly BlobContainerClient blobServiceClient;

		public LookupDataGenerator(OHEICSService service, IOptions<Settings> options)
		{
			_settings = options.Value;
			_service = service;
			blobServiceClient = new BlobContainerClient(_settings.StorageConnectionString, "lookup");
		}

		public async Task RefreshLookupData()
		{
			var stringBuilder = new StringBuilder();
			var stores = await GetStoreLookupData().ConfigureAwait(false);
			stringBuilder.AppendJoin(Environment.NewLine, stores.Select(x => $"{x.storeId},{x.storeName}"));

			await blobServiceClient.CreateIfNotExistsAsync().ConfigureAwait(false);
			await blobServiceClient.DeleteBlobIfExistsAsync(StoresFileName).ConfigureAwait(false);
			await blobServiceClient.UploadBlobAsync(StoresFileName, new BinaryData(stringBuilder.ToString())).ConfigureAwait(false);
		}

		public async Task RefreshItemLookupData(string storeId)
		{
			var menu = await _service.GetMenu(storeId).ConfigureAwait(false);
			GetIds(menu.Value);
			menuItems = menuItems.OrderBy(x => x.Item1).ToList();

			var stringBuilder = new StringBuilder();
			stringBuilder.AppendJoin(Environment.NewLine, menuItems.Select(x => $"{x.Id},{x.Name}"));
			await blobServiceClient.CreateIfNotExistsAsync().ConfigureAwait(false);
			await blobServiceClient.DeleteBlobIfExistsAsync(ItemsFileName).ConfigureAwait(false);
			await blobServiceClient.UploadBlobAsync(ItemsFileName, new BinaryData(stringBuilder.ToString())).ConfigureAwait(false);
		}

		private async Task<IEnumerable<(string storeName,int storeId)>> GetStoreLookupData()
		{
			var results = await _service.GetStores();
			return results.Value.Select(x => (x.StoreName, x.StoreId));
		}
	}
}
