using Azure.Storage.Blobs;

namespace PoS.TransactionServices
{
	public class BlobClientFactory : IBlobClientFactory
	{
		public BlobClient CreateBlobClient(string connectionString, string blobContainerName, string blobName)
		{
			return new BlobClient(connectionString, blobContainerName, blobName);
		}
	}
}
