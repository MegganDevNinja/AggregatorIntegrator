using Azure.Storage.Blobs;

namespace PoS.TransactionServices
{
	public interface IBlobClientFactory
	{
		BlobClient CreateBlobClient(string connectionString, string blobContainerName, string blobName);
	}
}
