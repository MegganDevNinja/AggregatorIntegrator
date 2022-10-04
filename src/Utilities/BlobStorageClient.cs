using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Common;
using Microsoft.Extensions.Options;

namespace Utilities
{
	internal class BlobStorageClient
	{
		private readonly BlobContainerClient blobServiceClient;

		public BlobStorageClient(IOptions<Settings> options)
		{
			blobServiceClient = new BlobContainerClient(options.Value.StorageConnectionString, "images");
		}

		public async IAsyncEnumerable<string> FileNames()
		{
			var results = blobServiceClient.GetBlobsAsync().AsPages();

			await foreach (Azure.Page<BlobItem> blobPage in results)
			{
				foreach (BlobItem blobItem in blobPage.Values)
				{
					yield return blobItem.Name;
				}
			}
		}
	}
}
