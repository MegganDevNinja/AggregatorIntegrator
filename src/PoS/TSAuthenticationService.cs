using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using PoS.TransactionServices;

namespace PoS
{
	public class TSAuthenticationService : ITSAuthenticationService
	{
		private readonly Settings _settings;
		private readonly HttpClient _httpAuthenticationClient;
		private ILogger<TSAuthenticationService> _logger;
		private readonly ICacheService _cacheService;


		public TSAuthenticationService(IOptions<Settings> settings, IHttpClientFactory clientFactory, ILogger<TSAuthenticationService> logger, ICacheService cacheService)
		{
			_settings = settings.Value;
			_httpAuthenticationClient = clientFactory.CreateClient(Constants.TransationServiceAuthClient);
			_logger = logger;
			_cacheService = cacheService;
		}

		public async Task<Result> Authorize()
		{
			var request = new AuthorizeRequest
			{
				client_id = _settings.TSApiSettings.ClientId,
				response_type = Constants.ResponseType,
				scope = Constants.TSScope,
				redirect_uri = Urls.RedirectUri,
				code_challenge = _settings.TSApiSettings.CodeChallenge,
				code_challenge_method = Constants.CodeChallengeMethod
			};

			var httpResponse = await _httpAuthenticationClient.SendAsync(CreateAuthorizeRequest(request, HttpMethod.Get, Urls.Authorize)).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			if (!httpResponse.IsSuccessStatusCode)
			{
				var response = JsonConvert.DeserializeObject<AuthorizeResponse>(body);
				_logger.LogTrace($"Error Authorizing to Transaction Services:{response.status} - {response.message} - {response.code}");
				return Result.Failure($"{response}");
			}

			return Result.Success(body);
		}

		public async Task<string> SignIn()
		{
			var request = new SignInRequest
			{
				username = _settings.TSApiSettings.Username,
				password = _settings.TSApiSettings.Password,
				orgname = _settings.TSApiSettings.OrgShortName
			};

			var httpResponse = await _httpAuthenticationClient.SendAsync(CreateHttpSignInRequest(request, HttpMethod.Post, Urls.SignIn)).ConfigureAwait(false);
			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
			var response = JsonConvert.DeserializeObject<SignInResponse>(body);

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace($"Error signing in to Transaction Services:{response.status} - {response.message} - {response.code}");
				return string.Empty;
			}

			return response.redirectUrl;
		}

		public async Task<Result<TokenResponse>> GetAccessTokenAuth(string authorizationCode)
		{
			var uri = new Uri(authorizationCode);
			var code = HttpUtility.ParseQueryString(uri.Query).Get("code");
			var request = new TokenRequest
			{
				grant_type = Constants.AuthCodeGrantType,
				code = code,
				client_id = _settings.TSApiSettings.ClientId,
				code_verifier = _settings.TSApiSettings.CodeVerifier
			};

			var httpResponse = await _httpAuthenticationClient.SendAsync(CreateHttpAuthTokenRequest(request, HttpMethod.Post, Urls.TokenAuth)).ConfigureAwait(false);
			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogError($"Error generating Transaction Services Auth token: {httpResponse.StatusCode} - {httpResponse.ReasonPhrase}");
				return Result.Failure<TokenResponse>("Failed to generate auth token");
			}

			try
			{
				var tokenData = JsonConvert.DeserializeObject<TokenResponse>(body);

				if (tokenData == null)
				{
					_logger.LogError($"Failed to deserialize token response: {body}");
					return Result.Failure<TokenResponse>("Failed to deserialize token response");
				}

				_cacheService.Set(tokenData.access_token, tokenData.refresh_token, tokenData.ExpiryDate.Date);

				return Result.Success(tokenData);
			}
			catch (JsonException ex)
			{
				_logger.LogError($"Failed to deserialize token response: {ex.Message}");
				return Result.Failure<TokenResponse>("Malformed token response.");
			}
		}

		private HttpRequestMessage CreateAuthorizeRequest(AuthorizeRequest request, HttpMethod method, string url)
		{
			var query = new FormUrlEncodedContent(new[]
				{
					new KeyValuePair<string, string>("client_id", request.client_id),
					new KeyValuePair<string, string>("response_type", request.response_type),
					new KeyValuePair<string, string>("scope", request.scope),
					new KeyValuePair<string, string>("redirect_uri", request.redirect_uri),
					new KeyValuePair<string, string>("code_challenge", request.code_challenge),
					new KeyValuePair<string, string>("code_challenge_method", request.code_challenge_method),
				}).ReadAsStringAsync().Result;

			var httpRequestMessage = new HttpRequestMessage(method, $"{url}?{query}");

			return httpRequestMessage;
		}

		private HttpRequestMessage CreateHttpAuthTokenRequest(TokenRequest request, HttpMethod method, string url)
		{
			var httpRequestMessage = new HttpRequestMessage(method, url)
			{
				Content = new FormUrlEncodedContent(new[]
				{
					new KeyValuePair<string, string>("grant_type", request.grant_type),
					new KeyValuePair<string, string>("code", request.code),
					new KeyValuePair<string, string>("client_id", request.client_id),
					new KeyValuePair<string, string>("code_verifier", request.code_verifier)
				}),
			};

			httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

			return httpRequestMessage;
		}

		private HttpRequestMessage CreateHttpSignInRequest(SignInRequest request, HttpMethod method, string url)
		{
			var httpRequestMessage = new HttpRequestMessage(method, url)
			{
				Content = new FormUrlEncodedContent(new[]
				{
					new KeyValuePair<string, string>("username", request.username),
					new KeyValuePair<string, string>("password", request.password),
					new KeyValuePair<string, string>("orgname", request.orgname),
				}),
			};

			httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

			return httpRequestMessage;
		}


	}
}
