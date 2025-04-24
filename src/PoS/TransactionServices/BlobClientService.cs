using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace PoS.TransactionServices
{
	public class BlobClientService : IBlobClientService
	{
		private readonly BlobClient _lookupBlobClient;
		private readonly Settings _settings;
		private string _tokenBlobName = "TSToken";
		private ILogger<BlobClientService> _logger;

		public BlobClientService(IOptions<Settings> settings, ILogger<BlobClientService> logger) 
		{
			_settings = settings.Value;
			_lookupBlobClient = new BlobClient(_settings.StorageConnectionString, Constants.LookUpBlobContainerName, _tokenBlobName);
			_logger = logger;
		}

		public async Task<Result<TokenResponse>> ReadFromBlobAsync()
		{
			_logger.LogInformation("Downloading token blob from blob storage...");

			try
			{
				var tokenDataBlob = await _lookupBlobClient.DownloadContentAsync();

				if (tokenDataBlob.Value is null || tokenDataBlob.Value.Content is null)
				{
					_logger.LogError("Could not retrieve blob from blob storage");
					return Result.Failure<TokenResponse>("Someting went wrong trying to retrieve blob");
				}

				_logger.LogInformation("Successfully retrieved token blob.");
				var token = JsonConvert.DeserializeObject<TokenResponse>(tokenDataBlob.Value.Content.ToString());

				return token is null
					? Result.Failure<TokenResponse>("Failed to deserialize token")
					: Result.Success(token);
			}
			catch (Exception ex)
			{
				_logger.LogError($"Could not retrieve blob from blob storage: {ex.Message}");
				return Result.Failure<TokenResponse>("Someting went wrong trying to retrieve blob");
			}
		}

		public async Task SaveToBlobAsync(TokenResponse token)
		{
			try
			{
				token.InitializeExpiryDate();
				_logger.LogInformation("Attempting to upload blob to blob storage...");

				var tokenJson = JsonConvert.SerializeObject(token);
				using var stream = new MemoryStream(Encoding.UTF8.GetBytes(tokenJson));
				await _lookupBlobClient.UploadAsync(stream, overwrite: true);

				_logger.LogInformation("Token blob successfully uploaded to lookup blob container");

			}
			catch(Exception ex)
			{
				_logger.LogError($"Error uploading token blob to lookup blob container: {ex.Message}");
			}
			
		}
	}
}
