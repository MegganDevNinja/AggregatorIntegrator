using System;
using System.Threading;
using System.Threading.Tasks;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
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
		private DateTime _tokenExpiryDate;

		public TokenService(ILogger<TokenService> logger, IBlobClientService blobClientService, ICacheService cacheService,
			TSSignInService signInService)
		{
			_logger = logger;
			_blobClientService = blobClientService;
			_cacheService = cacheService;
			_signInService = signInService;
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

			if(blobToken.IsFailure)
			{
				_logger.LogError($"Token from blob storage could not be validated: {blobToken.Error}");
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
					_logger.LogInformation("Token still valid, no need to retrieve new token...");
					CacheToken(blobTokenResponse.Value);
				}
			}
			else
			{
				_logger.LogInformation("Token is null or has expired, retrieving new token...");

				var tokenResponse = await RetrieveNewTokenFromTS();

				if (tokenResponse.IsFailure)
				{
					_logger.LogError($"Failed to retrieve new token from TS: {tokenResponse.Error}");
					return Result.Failure<TokenResponse>("Failed to retrieve new token from TS");
				}

				_logger.LogError("New token successfully retrieved from TS...");
				return Result.Success(tokenResponse.Value);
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
