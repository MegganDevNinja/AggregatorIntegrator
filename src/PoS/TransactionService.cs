using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using PoS.TransactionServices;
using PoS.TransactionServices.Menus;
using PoS.TransactionServices.Orders;

namespace PoS
{
	public class TransactionService
	{
		private readonly ILogger<TransactionService> _logger;
		private readonly HttpClient _httpClient;
		private readonly HttpClient _httpAuthenticationClient;
		private readonly ICacheService _cacheService;
		private readonly Settings _settings;

		public TransactionService(ILogger<TransactionService> logger, IHttpClientFactory clientFactory, ICacheService cacheService, IOptions<Settings> options)
		{
			_logger = logger;
			_httpClient = clientFactory.CreateClient(Constants.TransactionServiceClient);
			_httpAuthenticationClient = clientFactory.CreateClient(Constants.TransationServiceAuthClient);
			_cacheService = cacheService;
			_settings = options.Value;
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

		public async Task<Result> GetAccessTokenAuth(string authorizationCode)
		{
			if (string.IsNullOrEmpty(authorizationCode))
			{
				_logger.LogTrace("Authorization code is null or empty");
				return Result.Failure("Authorization code returned null or empty");
			}
			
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

			var response = JsonConvert.DeserializeObject<TokenResponse>(body);

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace($"Error generating Transaction Services Auth token:{response.status} - {response.message} - {response.code}");
				return Result.Failure(httpResponse.StatusCode.ToString());
			}
			_cacheService.Set(response.id_token, response.refresh_token);

			return Result.Success();
		}

		public async Task<Result<TokenResponse>> GetAccessToken()
		{
			var refreshToken = _cacheService.GetRefreshToken();

			if (string.IsNullOrEmpty(refreshToken))
			{
				_logger.LogTrace("Refresh token returned null or empty");
				return Result.Failure<TokenResponse>("Refresh token returned null or empty");
			}

			var request = new TokenRequest
			{
				scope = Constants.TSScope,
				grant_type = Constants.TokenGrantType,
				client_id = _settings.TSApiSettings.ClientId,
				code_verifier = _settings.TSApiSettings.CodeVerifier,
				refresh_token = refreshToken
			};

			var httpResponse = await _httpAuthenticationClient.SendAsync(CreateHttpTokenRequest(request, HttpMethod.Post, Urls.TokenAuth)).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			var response = JsonConvert.DeserializeObject<TokenResponse>(body);

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace($"Failed to retrieve Transaction Services access token:{response.status} - {response.message} - {response.code}");
				return Result.Failure<TokenResponse>($"{response}");
			}

			_cacheService.Set(response.id_token, response.refresh_token);

			return Result.Success(response);
		}

		private HttpRequestMessage CreateHttpTokenRequest(TokenRequest request, HttpMethod method, string url)
		{
			var httpRequestMessage = new HttpRequestMessage(method, url)
			{
				Content = new FormUrlEncodedContent(new[]
				{
					new KeyValuePair<string, string>("scope", request.scope),
					new KeyValuePair<string, string>("grant_type", request.grant_type),
					new KeyValuePair<string, string>("client_id", request.client_id),
					new KeyValuePair<string, string>("refresh_token", request.refresh_token)
				}),
			};

			httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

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

		public async Task<Result<MenuSummariesResponse>> GetMenuSummaries(string LocRef, string RvcRef)
		{
			await SetupAccessToken();

			var request = new MenuSummariesRequest
			{
				OrgShortName = _settings.TSApiSettings.OrgShortName,
				LocRef = LocRef,//"101015", //StoreId
				RvcRef = RvcRef//"301" //Aggregator
			};

			var httpResponse = await _httpClient.SendAsync(CreateMenuSummaryRequest(request, HttpMethod.Get, Urls.MenuSummary)).ConfigureAwait(false);
			
			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			var response = JsonConvert.DeserializeObject<MenuSummariesResponse>(body);

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace($"Error getting menu summaries:{response} - {response.message} - {response.code}");
				return Result.Failure<MenuSummariesResponse>($"{response}");
			}

			return Result.Success(response);
		}

		public async Task<Result<MenuResponse>> GetMenu(string menuId, string orgShortName, string locRef, string rvcRef)
		{
			await SetupAccessToken();

			var httpResponse = await _httpClient.SendAsync(CreateMenuRequest(menuId, orgShortName, locRef, rvcRef, HttpMethod.Get, Urls.Menu)).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
			   
			var response = JsonConvert.DeserializeObject<MenuResponse>(body);

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace($"Error getting menu:{response} - {response.title} - {response.status} - {response.detail}");
				return Result.Failure<MenuResponse>($"{response}");
			}

			return Result.Success(response);

		}

		private HttpRequestMessage CreateMenuSummaryRequest(MenuSummariesRequest request, HttpMethod method, string url)
		{
			var query = new FormUrlEncodedContent(new[]
				{
					new KeyValuePair<string, string>("OrgShortName", request.OrgShortName),
					new KeyValuePair<string, string>("LocRef", request.LocRef),
					new KeyValuePair<string, string>("RvcRef", request.RvcRef)
				}).ReadAsStringAsync().Result;

			var httpRequestMessage = new HttpRequestMessage(method, $"{_httpClient.BaseAddress}{url}?{query}");

			return httpRequestMessage;
		}

		private HttpRequestMessage CreateMenuRequest(string menuId, string orgShortName, string locRef, string rvcRef, HttpMethod method, string url)
		{
			var httpRequestMessage = new HttpRequestMessage(method, $"{_httpClient.BaseAddress}{url}{menuId}");
			httpRequestMessage.Headers.Add(Constants.SimphonyOrgShortName, orgShortName);
			httpRequestMessage.Headers.Add(Constants.SimphonyLocRef, locRef);
			httpRequestMessage.Headers.Add(Constants.SimphonyRvcRef, rvcRef);

			return httpRequestMessage;
		}

		public async Task<Result<PostCheckResponse>> PostCheck(PostCheckRequest request, string orgShortName, string locRef, string rvcRef)
		{
			try
			{
				await SetupAccessToken();
				
				var httpResponse = await _httpClient.PostAsync($"{_httpClient.BaseAddress}{Urls.Checks}", CreatePostCheckRequest(request, orgShortName, locRef, rvcRef));

				var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

				_logger.LogTrace("Response from TS Place Order endpoint: {placeOrderResponse}", JsonConvert.SerializeObject(body));

				var response = JsonConvert.DeserializeObject<PostCheckResponse>(body);

				if (!httpResponse.IsSuccessStatusCode)
				{
					_logger.LogTrace($"Error Posting Check:{body} - {request.header.checkName} - LocRef: {locRef} - RvcRef: {rvcRef}");
					return Result.Failure<PostCheckResponse>($"{body}");
				}

				return Result.Success(response);
			}
			catch (Exception ex)
			{
				_logger.LogError($"Exception Posting Check:{ex.Message} - LocRef : {locRef} - RvcRef: {rvcRef} - {request.header.checkName}, Exception: {ex}");
				return Result.Failure<PostCheckResponse>($"{ex.Message}");
			}
		}

		private async Task<Result<TokenResponse>> SetupAccessToken()
		{
			Result<TokenResponse> tokenResponse = new TokenResponse();
			var accessToken = _cacheService.Get();

			if (string.IsNullOrEmpty(accessToken))
			{
				tokenResponse = await GetAccessToken();
			}

			if(tokenResponse.IsFailure)
			{
				_logger.LogTrace($"Failed to retrieve new access token from TS: {tokenResponse.Value.message}");
				return Result.Failure<TokenResponse>($"{tokenResponse}");
			}

			SetAuthenticationHeader(tokenResponse, accessToken);

			return tokenResponse;
		}

		private void SetAuthenticationHeader(Result<TokenResponse> tokenResponse, string? accessToken)
		{
			var token = tokenResponse.Value.id_token ?? accessToken;
			var tokenType = tokenResponse.Value.token_type ?? Constants.TokenType;

			_httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(tokenType, token);
		}

		private StringContent CreatePostCheckRequest(PostCheckRequest request, string orgShortName, string locRef, string rvcRef)
		{
			var jsonRequest = JsonConvert.SerializeObject(request);
			_logger.LogTrace("Sending to TS place order endpoint:{jsonRequest}", jsonRequest);
			
			var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
			content.Headers.Add(Constants.SimphonyOrgShortName, orgShortName);
			content.Headers.Add(Constants.SimphonyLocRef, locRef);
			content.Headers.Add(Constants.SimphonyRvcRef, rvcRef);

			return content;
		}

	}
}
