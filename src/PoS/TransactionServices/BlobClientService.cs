using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
		private IBlobClientFactory _blobClientFactory;

		public BlobClientService(IOptions<Settings> settings, IBlobClientFactory blobClientFactory, ILogger<BlobClientService> logger)
		{
			_settings = settings.Value;
			_blobClientFactory = blobClientFactory;
			_logger = logger;
			_lookupBlobClient = new BlobClient(_settings.StorageConnectionString, Constants.LookUpBlobContainerName, _tokenBlobName);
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
				var bytes = Encoding.UTF8.GetBytes(tokenJson);

				if (bool.Parse(_settings.CanRefreshToken))
				{
					foreach (var connectionString in _settings.StorageConnectionStrings)
					{
						using var stream = new MemoryStream(bytes);
						var blobClient = _blobClientFactory.CreateBlobClient(connectionString, Constants.LookUpBlobContainerName, _tokenBlobName);
						await blobClient.UploadAsync(stream, overwrite: true);

						_logger.LogInformation($"Token blob successfully uploaded to {blobClient.AccountName} lookup blob container under '{_tokenBlobName}'");
					}
					return;
				}

				_logger.LogInformation("Saving of token blob not enabled for this environment...");
				return;
			}
			catch (Exception ex)
			{
				_logger.LogError($"Error uploading token blob to lookup blob container: {ex.Message}");
			}
		}
	}
}
