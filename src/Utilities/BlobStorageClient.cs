using AggregatorIntegrator.Contracts;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Common;
using Microsoft.Extensions.Options;

namespace Utilities
{
	public class BlobStorageClient
	{
		private readonly BlobServiceClient _blobServiceClient;
		private readonly string _defaultContainerName = "images";
		private readonly string _kioskContainerName = "kioskimages";

		public BlobStorageClient(IOptions<Settings> options)
		{
			_blobServiceClient = new BlobServiceClient(options.Value.StorageConnectionString);
		}

		public async IAsyncEnumerable<string> FileNames(OrderAggregator aggregator)
		{	
			var containerName = aggregator == OrderAggregator.Kiosk ? _kioskContainerName : _defaultContainerName;
			var blobContainerClient = _blobServiceClient.GetBlobContainerClient(containerName);

			await foreach (Azure.Page<BlobItem> blobPage in blobContainerClient.GetBlobsAsync().AsPages())
			{
				foreach (BlobItem blobItem in blobPage.Values)
				{
					yield return blobItem.Name;
				}
			}
		}
	}
}
