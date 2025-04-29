using System;
using System.Threading;
using System.Threading.Tasks;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TransactionServices;

namespace PoS.TransactionServices
{
	public class TokenService : ITokenService, IHostedService
	{
		private readonly ILogger<TokenService> _logger;
		private readonly IBlobClientService _blobClientService;
		private readonly ICacheService _cacheService;
		private readonly TSSignInService _signInService;
		private TokenResponse _tokenBlobResponse = new();
		private readonly Settings _settings;

		public TokenService(ILogger<TokenService> logger, IBlobClientService blobClientService, ICacheService cacheService,
			TSSignInService signInService, IOptions<Settings> settings)
		{
			_logger = logger;
			_blobClientService = blobClientService;
			_cacheService = cacheService;
			_signInService = signInService;
			_settings = settings.Value;
		}

		public async Task StartAsync(CancellationToken cancellationToken)
		{
			await ValidateOrRefreshTokenAsync();
		}

		public Task StopAsync(CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}

		public async Task<TokenResponse> ValidateOrRefreshTokenAsync()
		{
			var blobTokenResponse = await _blobClientService.ReadFromBlobAsync();

			var blobToken = await ValidateTokenFromBlobStorage(blobTokenResponse);

			if (string.IsNullOrEmpty(blobToken.Value.access_token) || blobToken.IsFailure)
			{
				_logger.LogInformation(string.IsNullOrEmpty(blobToken.Value.access_token)
									? "Token refresh not enabled for this environment..."
									: $"Token could not be validated: {blobToken.Error}");

				return null;
			}

			return blobToken.Value;
		}

		public async Task<Result<TokenResponse>> ValidateTokenFromBlobStorage(Result<TokenResponse> blobTokenResponse)
		{
			if (blobTokenResponse.IsSuccess)
			{
				_tokenBlobResponse = blobTokenResponse.Value;

				if (!blobTokenResponse.Value.IsExpired && blobTokenResponse.Value is not null)
				{
					_logger.LogInformation($"Token still valid until {blobTokenResponse.Value.ExpiryDate.Date}, no need to retrieve new token...");
					CacheToken(blobTokenResponse.Value);
				}
				else
				{
					_logger.LogInformation("Token is null or has expired, retrieving new token...");

					if (bool.Parse(_settings.CanRefreshToken))
					{
						var tokenResponse = await RetrieveNewTokenFromTS();

						if (tokenResponse.IsFailure)
						{
							_logger.LogError($"Failed to retrieve new token from TS: {tokenResponse.Error}");
							return Result.Failure<TokenResponse>("Failed to retrieve new token from TS");
						}

						_logger.LogError("New token successfully retrieved from TS...");
						return Result.Success(tokenResponse.Value);
					}

					_logger.LogInformation("Token refresh not enabled for this environment...");
					return Result.Success(new TokenResponse());
				}
			}
			else
			{
				_logger.LogError("Failed to retrieve token from blob storage, treating token as expired...");

				if (bool.Parse(_settings.CanRefreshToken))
				{
					_logger.LogInformation("Attempting to retrieve new token from TS...");
					var tokenResponse = await RetrieveNewTokenFromTS();

					if (tokenResponse.IsFailure)
					{
						_logger.LogError($"Failed to retrieve new token from TS: {tokenResponse.Error}");
						return Result.Failure<TokenResponse>("Failed to retrieve new token from TS");
					}

					_logger.LogInformation("New token successfully retrieved from TS...");
					return Result.Success(tokenResponse.Value);
				}

				_logger.LogInformation("Token refresh not enabled for this environment...");
				return Result.Success(new TokenResponse());
			}
			
			return Result.Success(blobTokenResponse.Value);
		}

		private async Task<Result<TokenResponse>> RetrieveNewTokenFromTS()
		{
			try
			{
				var tokenResponse = await _signInService.GetToken(CancellationToken.None);

				if (tokenResponse.IsFailure)
				{
					_logger.LogInformation($"Failed to retrieve new token from TS: {tokenResponse.Error}");
					return Result.Failure<TokenResponse>("Failed to retrieve new token from TS");
				}

				_logger.LogInformation("Token successfully retrieved from TS, saving to blob storage...");
				await _blobClientService.SaveToBlobAsync(tokenResponse.Value);

				CacheToken(tokenResponse.Value);
				return Result.Success(tokenResponse.Value);
			}
			catch(Exception ex)
			{
				_logger.LogError($"Failed to successfully upload blob: {ex.Message}");
				return Result.Failure<TokenResponse>("Failed to successfully upload blob to blob storage");
			}
		}

		public async Task<TokenResponse> GetTokenBlob()
		{
			if(_tokenBlobResponse?.ExpiryDate.Date == DateTime.MinValue.Date)
			{
				_tokenBlobResponse = await ValidateOrRefreshTokenAsync();

				return _tokenBlobResponse;
			}

			return _tokenBlobResponse;
		}

		private void CacheToken(TokenResponse? token)
		{
			_cacheService.Set(token.access_token, token.refresh_token, token.ExpiryDate.Date);
			_logger.LogInformation("Token successfully cached.");
		}

	}
}
