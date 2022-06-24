using System.Text;
using Azure.Storage.Blobs;
using Common;
using Microsoft.Extensions.Options;
using PoS;

namespace OHEICSTester
{
	internal class LookupDataGenerator
	{
		private const string StoresFileName = "stores.csv";
		private Settings _settings;
		private OHEICSService _service;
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

		private async Task<IEnumerable<(string storeName,int storeId)>> GetStoreLookupData()
		{
			var results = await _service.GetStores();
			return results.Value.Select(x => (x.StoreName, x.StoreId));
		}
	
	}
}
