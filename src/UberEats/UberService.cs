using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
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
        
        public UberService(ILogger<UberService> logger, IHttpClientFactory clientFactory, IOptions<Settings> options)
        {
            _httpLoginClient = clientFactory.CreateClient(Constants.UberEatsLogin);
            _httpClient = clientFactory.CreateClient(Constants.UberEatsClient);
            _settings = options.Value;
			_logger = logger;
        }

		public async Task<Result<GetDetailsResponse>> GetOrderDetails(string orderId) =>
			await GetAccessToken()
					.Bind(() => GetOrder(orderId))
					.OnFailure(result => _logger.LogError(result))
					.Finally(result => result);

        public async Task<Result> OrderPlaced(string orderId) =>
            await GetAccessToken()
                    .Bind(() => AcceptOrder(orderId))
					.OnFailure(result => _logger.LogError(result))
					.Finally(result => result);

        public async Task<Result> OrderFailed(string orderId) =>
            await GetAccessToken()
                    .Bind(() => DenyOrder(orderId))
					.OnFailure(result => _logger.LogError(result))
					.Finally(result => result);

		public async Task<Result<UberEatsMenu>> GetMenu(string storeId) =>
			await GetAccessToken()
					.Bind(async () => await GetMenuCall(storeId))
					.OnFailure(result => _logger.LogError(result))
					.Finally(result => result);

		public async Task<Result> UploadMenu(UberEatsMenu menu, string uberStoreId) =>
			await GetAccessToken()
					.Bind(async () =>
					{
						var r = await SendRequest<string>(menu, $"v2/eats/stores/{uberStoreId}/menus", HttpMethod.Put);
						return r;
					})
					.OnFailure(result => _logger.LogError(result))
					.Finally(result => result);

		public async Task<Result<GetStoresResponse>> GetAllStores() =>
			await GetAccessToken()
				.Bind(async () => await GetStores())
				.OnFailure(result => _logger.LogError(result))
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
			//var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.uber.com{Urls.Order}{orderId}");

            var httpResponse = await _httpClient.SendAsync(request).ConfigureAwait(false);

			if (!httpResponse.IsSuccessStatusCode)
				return Result.Failure<GetDetailsResponse>(httpResponse.StatusCode.ToString());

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

		private async Task<Result> GetAccessToken()
        {
            var request = new TokenRequest
            {
                scope = "eats.order eats.store eats.store.orders.cancel eats.store.orders.read eats.store.status.write",
                grant_type = "client_credentials",
                client_id = _settings.UberEatsApiSettings.Id,
                client_secret = _settings.UberEatsApiSettings.Secret
            };
			var httpResponse = await _httpLoginClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, Urls.Auth)).ConfigureAwait(false);
			//var httpResponse = await _httpLoginClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, $"https://login.uber.com{Urls.Auth}")).ConfigureAwait(false);

			if (!httpResponse.IsSuccessStatusCode)
			{
				return Result.Failure(httpResponse.StatusCode.ToString());
			}

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            var response = JsonConvert.DeserializeObject<TokenResponse>(body);

            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", response.access_token);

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

        private static HttpRequestMessage CreateHttpRequest<T>(T request, HttpMethod method, string url) where T : class
        {
            var json = JsonConvert.SerializeObject(request);
            var parameters = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

            return new HttpRequestMessage(method, url) { Content = new FormUrlEncodedContent(parameters) };
        }
    }
}
