using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Persistence;
using UberEats.Auth;
using UberEats.Menu;
using UberEats.Order;

namespace UberEats
{
	public class UberService
	{
		private readonly ILogger _logger;
		private readonly HttpClient _httpLoginClient;
        private readonly HttpClient _httpClient;
        private readonly Settings _settings;
		private readonly ICacheService _cacheService;
		
        
        public UberService(ILogger<UberService> logger, IHttpClientFactory clientFactory, IOptions<Settings> options, ICacheService cacheService)
        {
            _httpLoginClient = clientFactory.CreateClient(Constants.UberEatsLogin);
            _httpClient = clientFactory.CreateClient(Constants.UberEatsClient);
            _settings = options.Value;
			_logger = logger;
			_cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        }

		public async Task<Result<GetDetailsResponse>> GetOrderDetails(string orderId) =>
			await GetAccessToken(orderId)
					.Bind(() => GetOrder(orderId))
					.TapError(result => _logger.LogError(result))
					.Finally(result => result);

        public async Task<Result> OrderPlaced(string orderId) =>
            await GetAccessToken(orderId)
                    .Bind(() => AcceptOrder(orderId))
					.TapError(result => _logger.LogError(result))
					.Finally(result => result);

        public async Task<Result> OrderFailed(string orderId) =>
            await GetAccessToken(orderId)
                    .Bind(() => DenyOrder(orderId))
					.TapError(result => _logger.LogError(result))
					.Finally(result => result);

		public async Task<Result<UberEatsMenu>> GetMenu(string storeId) =>
			await GetAccessToken(storeId)
					.Bind(async () => await GetMenuCall(storeId))
					.TapError(result => _logger.LogError(result))
					.Finally(result => result);

		public async Task<Result> UploadMenu(UberEatsMenu menu, string uberStoreId) =>
			await GetAccessToken(uberStoreId)
					.Bind(async () =>
					{
						var r = await SendMenuUploadRequest<string>(menu, $"v2/eats/stores/{uberStoreId}/menus", HttpMethod.Put);
						return r;
					})
					.TapError(result => _logger.LogError(result))
					.Finally(result => result);

		public async Task<Result<GetStoresResponse>> GetAllStores() =>
			await GetAccessToken("All Stores")
				.Bind(async () => await GetStores())
				.TapError(result => _logger.LogError(result))
				.Finally(result => result);	


		private async Task<Result> AcceptOrder(string orderId)
        {
			var request = new AcceptRequest
			{
				reason = "Order has been accepted"
			};
			return await SendRequest<string>(request, $"{Urls.Orders}{orderId}{Urls.OrderAccept}", HttpMethod.Post);
        }

        private async Task<Result> DenyOrder(string orderId)
        {
			var request = new DenyRequest();
			return await SendRequest<string>(request, $"{Urls.Orders}{orderId}{Urls.OrderDeny}", HttpMethod.Post);
        }

        private async Task<Result> CancelOrder(string orderId)
        {
			var request = new CancelRequest();
			return await SendRequest<string>(request, $"{Urls.Orders}{orderId}{Urls.OrderCancel}", HttpMethod.Post);
        }

        private async Task<Result<GetDetailsResponse>> GetOrder(string orderId)
        {
			var request = new HttpRequestMessage(HttpMethod.Get, $"{Urls.Order}{orderId}");

            var httpResponse = await _httpClient.SendAsync(request).ConfigureAwait(false);

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace($"Uber Get Order Details Response: {httpResponse.StatusCode} - {httpResponse.ReasonPhrase}");
				return Result.Failure<GetDetailsResponse>(httpResponse.StatusCode.ToString());
			}

            var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            var response = JsonConvert.DeserializeObject<GetDetailsResponse>(body);

            return response;
        }

		private async Task<Result<UberEatsMenu>> GetMenuCall(string storeId)
		{
			var request = new { menu_type = "MENU_TYPE_FULFILLMENT_DELIVERY" };
			return await SendRequest<UberEatsMenu>(request, $"/v2/eats/stores/{storeId}/menus", HttpMethod.Get);
		}

		private async Task<Result<GetStoresResponse>> GetStores()
		{
			var request = new HttpRequestMessage(HttpMethod.Get, $"{Urls.Stores}");
			
			var httpResponse = await _httpClient.SendAsync(request).ConfigureAwait(false);

			if (!httpResponse.IsSuccessStatusCode)
				return Result.Failure<GetStoresResponse>(httpResponse.StatusCode.ToString());

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			var response = JsonConvert.DeserializeObject<GetStoresResponse>(body);

			return response;

		}

		private async Task<Result> GetAccessToken(string transactionIdentifier)
        {
			var token = _cacheService.Get(AggregatorIntegrator.Contracts.OrderAggregator.UberEats);
			if (token is null)
			{
				var request = new TokenRequest
				{
					scope = "eats.order eats.store eats.store.orders.cancel eats.store.orders.read eats.store.status.write",
					grant_type = "client_credentials",
					client_id = _settings.UberEatsApiSettings.Id,
					client_secret = _settings.UberEatsApiSettings.Secret
				};
				var httpResponse = await _httpLoginClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, Urls.Auth)).ConfigureAwait(false);

				if (!httpResponse.IsSuccessStatusCode)
				{
					_logger.LogTrace($"Uber Get Access Token Response: {httpResponse.StatusCode} - {httpResponse.ReasonPhrase} : TransactionIdentifier : {transactionIdentifier}");
					return Result.Failure(httpResponse.StatusCode.ToString());
				}

				var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

				var response = JsonConvert.DeserializeObject<TokenResponse>(body);

				_cacheService.Set(AggregatorIntegrator.Contracts.OrderAggregator.UberEats, response.access_token);
				_cacheService.GetTTL();

				token = response.access_token;
			}
            
            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            return Result.Success();
        }

        private async Task<Result<T>> SendRequest<T>(object request, string endpoint, HttpMethod method)
        {
			var req = new HttpRequestMessage(method, $"{endpoint}")
			{
				Content = new StringContent(JsonConvert.SerializeObject(request))
			};
			
			var httpResponse = await _httpClient.SendAsync(req).ConfigureAwait(false);

            if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace("Error trying to reach Uber Eats: {httpResponse}", httpResponse);

				var errorBody = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

				var errorResponse = JsonConvert.DeserializeObject<MenuResponse>(errorBody);

				if (errorResponse is null)
					return Result.Failure<T>(httpResponse.StatusCode.ToString());

				return Result.Failure<T>(errorResponse.message);
            }

            var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            var response = JsonConvert.DeserializeObject<T>(body);

            return Result.Success<T>(response);
        }

		private async Task<Result<T>> SendMenuUploadRequest<T>(object request, string endpoint, HttpMethod method)
		{
			var req = CreateRequest(request, endpoint, method);
			
			var httpResponse = await _httpClient.SendAsync(req).ConfigureAwait(false);

			return httpResponse.IsSuccessStatusCode ?
				Result.Success<T>(JsonConvert.DeserializeObject<T>(await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false))) :
				ParseErrorResponse<T>(httpResponse.Content);
		}

		private HttpRequestMessage CreateRequest(object request, string endpoint, HttpMethod method)
		{
			//Compress object to optimize processing time when sending the request 
			byte[] compressedData = CompressString(JsonConvert.SerializeObject(request));
			
			var req = new HttpRequestMessage(method, $"{endpoint}")
			{
				Content = new ByteArrayContent(compressedData)
			};

			req.Content.Headers.ContentEncoding.Add("gzip");
			req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

			return req;
		}

		private static byte[] CompressString(string text)
		{
			var buffer = Encoding.UTF8.GetBytes(text);
			using var memoryStream = new MemoryStream();
			using (var gZipStream = new GZipStream(memoryStream, CompressionMode.Compress))
			{
				gZipStream.Write(buffer, 0, buffer.Length);
			}
			return memoryStream.ToArray();
		}

		private Result<T> ParseErrorResponse<T>(HttpContent content)
		{
			var errorBody = content.ReadAsStringAsync().ConfigureAwait(false).GetAwaiter().GetResult();
			var errorResponse = JsonConvert.DeserializeObject<MenuResponse>(errorBody);

			return errorResponse is null ?
				Result.Failure<T>(content.Headers.ToString()) :
				Result.Failure<T>(errorResponse.message);
		}



		private static HttpRequestMessage CreateHttpRequest<T>(T request, HttpMethod method, string url) where T : class
        {
            var json = JsonConvert.SerializeObject(request);
            var parameters = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

            return new HttpRequestMessage(method, url) { Content = new FormUrlEncodedContent(parameters) };
        }
    }
}
