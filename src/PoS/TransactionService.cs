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
using TransactionServices;

namespace PoS
{
	public class TransactionService
	{
		private readonly ILogger<TransactionService> _logger;
		private readonly HttpClient _httpClient;
		private readonly HttpClient _httpAuthenticationClient;
		private readonly ICacheService _cacheService;
		private readonly Settings _settings;
		private readonly ITokenService _tokenService;
		private readonly TSSignInService _tsSignInService;

		public TransactionService(ILogger<TransactionService> logger, IHttpClientFactory clientFactory, ICacheService cacheService, IOptions<Settings> options, ITokenService tokenService,
			TSSignInService tSSignInService)
		{
			_logger = logger;
			_httpClient = clientFactory.CreateClient(Constants.TransactionServiceClient);
			_httpAuthenticationClient = clientFactory.CreateClient(Constants.TransationServiceAuthClient);
			_cacheService = cacheService;
			_settings = options.Value;
			_tokenService = tokenService;
			_tsSignInService = tSSignInService;
		}

		public async Task<Result<MenuSummariesResponse>> GetMenuSummaries(string LocRef, string RvcRef)
		{
			_logger.LogInformation("Setting up access token...");
			var accessToken = await SetupAccessToken();

			if(accessToken.IsFailure)
			{
				_logger.LogTrace($"Access token could not be successfully setup:{accessToken.Error}");
				return Result.Failure<MenuSummariesResponse>($"{accessToken.Error}");
			}

			var request = new MenuSummariesRequest
			{
				OrgShortName = _settings.TSApiSettings.OrgShortName,
				LocRef = LocRef,//StoreId
				RvcRef = RvcRef//Aggregator revenue centre
			};

			var httpResponse = await _httpClient.SendAsync(CreateMenuSummaryRequest(request, HttpMethod.Get, Urls.MenuSummary)).ConfigureAwait(false);
			
			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			var response = JsonConvert.DeserializeObject<MenuSummariesResponse>(body);

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace($"Error getting menu summaries:{httpResponse.ReasonPhrase}");
				return Result.Failure<MenuSummariesResponse>($"{response}");
			}

			return Result.Success(response);
		}

		public async Task<Result<MenuResponse>> GetMenu(string menuId, string orgShortName, string locRef, string rvcRef)
		{
			var accessToken = await SetupAccessToken();

			if (accessToken.IsFailure)
			{
				_logger.LogTrace($"Access token could not be successfully setup:{accessToken.Error}");
				return Result.Failure<MenuResponse>($"{accessToken.Error}");
			}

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

		public async Task<Result<PostCheckResponse>> PostCheckAsync(PostCheckRequest request, string orgShortName, string locRef, string rvcRef)
		{
			try
			{
				var accessToken = await SetupAccessToken(true);

				if (accessToken.IsFailure)
				{
					_logger.LogTrace($"Access token could not be successfully setup:{accessToken.Error}");
					return Result.Failure<PostCheckResponse>($"{accessToken.Error}");
				}

				using var postCheckRequest = CreatePostCheckRequest(request, orgShortName, locRef, rvcRef, accessToken.Value);

				var httpResponse = await _httpClient.SendAsync(postCheckRequest, completionOption: HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);

				var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false) ?? string.Empty;

				if (!httpResponse.IsSuccessStatusCode)
				{
					_logger.LogTrace($"Error Posting Check:{body} - {request.header.checkName} - LocRef: {locRef} - RvcRef: {rvcRef}");
					return Result.Failure<PostCheckResponse>($"{body}");
				}

				_logger.LogTrace("Response from TS Place Order endpoint: {placeOrderResponse}", JsonConvert.SerializeObject(body));

				var response = JsonConvert.DeserializeObject<PostCheckResponse>(body);

				return Result.Success(response);
			}
			catch (Exception ex)
			{
				_logger.LogError($"Exception Posting Check:{ex.Message} - LocRef : {locRef} - RvcRef: {rvcRef} - {request.header.checkName}, Exception: {ex}");
				return Result.Failure<PostCheckResponse>($"{ex.Message}");
			}
		}

		private async Task<Result<string>> SetupAccessToken(bool isPostCheckRequest = false)
		{
			var accessToken = await GetValidTokenAsync();
			
			if(string.IsNullOrEmpty(accessToken))
			{
				_logger.LogError("Access token returned null or empty, can't set request authentication header");
				return Result.Failure<string>("Access token returned null or empty, can't set request authentication header");
			}

			if(!isPostCheckRequest)
				SetAuthenticationHeader(accessToken);

			return Result.Success(accessToken);
		}

		private void SetAuthenticationHeader(string accessToken)
		{
			_httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(Constants.TokenType, accessToken);
		}

		private async Task<string> GetValidTokenAsync()
		{
			_logger.LogInformation("Retrieving token from blob storage...");
			var blobToken = await _tokenService.GetTokenBlob();

			if (IsValid(blobToken))
			{
				_logger.LogInformation($"Token is still valid until {blobToken.ExpiryDate.Date}, no need to renew token.");
				return blobToken.access_token;
			}

			_logger.LogInformation("Blob token expired or is invalid, refreshing token...");
			var refreshedToken = await _tokenService.ValidateOrRefreshTokenAsync();

			return IsValid(refreshedToken)
				? refreshedToken.access_token
				: _cacheService.Get()?.AccessToken ?? refreshedToken.access_token;
		}

		private bool IsValid(TokenResponse token)
		{
			return token is not null && !token.IsExpired && !string.IsNullOrEmpty(token.access_token);
		}

		private HttpRequestMessage CreatePostCheckRequest(PostCheckRequest request, string orgShortName, string locRef, string rvcRef, string accessToken)
		{
			var jsonRequest = JsonConvert.SerializeObject(request);
			_logger.LogTrace($"Sending to TS place order endpoint:{jsonRequest}");

			var endpointUrl = new Uri($"{_httpClient.BaseAddress}{Urls.Checks}");

			var message = new HttpRequestMessage(HttpMethod.Post, endpointUrl)
			{
				Content = new StringContent(jsonRequest, Encoding.UTF8, "application/json")
			};

			message.Headers.Authorization = new AuthenticationHeaderValue(Constants.TokenType, accessToken);
			message.Headers.Add(Constants.SimphonyOrgShortName, orgShortName);
			message.Headers.Add(Constants.SimphonyLocRef, locRef);
			message.Headers.Add(Constants.SimphonyRvcRef, rvcRef);

			return message;
		}

	}
}
