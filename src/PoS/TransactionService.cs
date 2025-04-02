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
				_logger.LogTrace($"Error getting menu summaries:{httpResponse.ReasonPhrase}");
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

			_logger.LogInformation("Getting token from cache...");
			var cachedToken = _cacheService.Get();

			if (string.IsNullOrEmpty(cachedToken?.AccessToken) || DateTime.UtcNow.Date >= (cachedToken.ExpiryDate - TimeSpan.FromDays(1)))
			{
				_logger.LogInformation("Cached token returned null or has expired, retrieving new token...");
				tokenResponse = await _tokenService.ValidateOrRefreshTokenAsync();
			}

			if(tokenResponse.IsFailure)
			{
				_logger.LogTrace($"Failed to retrieve new access token from TS: {tokenResponse.Value.message}");
				return Result.Failure<TokenResponse>($"{tokenResponse}");
			}

			var accessToken = string.IsNullOrEmpty(cachedToken?.AccessToken)
				? tokenResponse.Value.access_token
				: cachedToken?.AccessToken;
			
			SetAuthenticationHeader(accessToken);

			return Result.Success(tokenResponse.Value);
		}

		private void SetAuthenticationHeader(string accessToken)
		{
			_httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(Constants.TokenType, accessToken);
		}

		private StringContent CreatePostCheckRequest(PostCheckRequest request, string orgShortName, string locRef, string rvcRef)
		{
			var jsonRequest = JsonConvert.SerializeObject(request);
			_logger.LogTrace($"Sending to TS place order endpoint:{jsonRequest}");
			
			var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
			content.Headers.Add(Constants.SimphonyOrgShortName, orgShortName);
			content.Headers.Add(Constants.SimphonyLocRef, locRef);
			content.Headers.Add(Constants.SimphonyRvcRef, rvcRef);

			return content;
		}

	}
}
