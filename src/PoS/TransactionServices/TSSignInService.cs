using System.Threading;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using PoS.TransactionServices;

namespace TransactionServices
{
	public class TSSignInService
	{
		private readonly ITSAuthenticationService _authService;
		private readonly ILogger<TSSignInService> _logger;

		public TSSignInService(ITSAuthenticationService authService, ILogger<TSSignInService> logger)
		{
			_authService = authService;
			_logger = logger;
		}

		public async Task<Result<TokenResponse>> GetToken(CancellationToken cancellationToken)
		{
			_logger.LogInformation("Authorizing access to TS...");
			var authorize = await _authService.Authorize();

			if(authorize.IsFailure)
			{
				_logger.LogError($"Could not authorize into TS: {authorize.Error}");
				return Result.Failure<TokenResponse>("Failed to get TS authorization");
			}

			var authorizationCode = await _authService.SignIn();
			if (string.IsNullOrEmpty(authorizationCode))
			{
				_logger.LogTrace("Authorization code is null or empty");
				return Result.Failure<TokenResponse>("Authorization code is null or empty");
			}

			_logger.LogInformation("Successfully signed into TS...");

			var tokenResponse = await _authService.GetAccessTokenAuth(authorizationCode);

			if(tokenResponse.IsFailure)
			{
				_logger.LogTrace($"Failed to retrieve access token: {tokenResponse.Error}");
				return Result.Failure<TokenResponse>("Failed to retrieve access token");
			}

			_logger.LogInformation("Successfully retrieved token from TS.");

			return Result.Success(tokenResponse.Value);
			
		}
	}
}
