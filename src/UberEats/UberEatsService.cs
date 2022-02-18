using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using UberEats.Auth;
using UberEats.Order;

namespace UberEats
{
    public class UberEatsService
    {
        private readonly HttpClient _httpLoginClient;
        private readonly HttpClient _httpClient;
        private readonly Settings _settings;
        private readonly Uri _href;
        private string _bearerToken;

        public UberEatsService(IHttpClientFactory clientFactory, IOptions<Settings> options)
        {
            _httpLoginClient = clientFactory.CreateClient(Constants.UberEatsLogin);
            _httpClient = clientFactory.CreateClient(Constants.UberEatsClient);
            _settings = options.Value;
        }

        public async Task<Result<GetDetailsResponse>> GetOrderDetails(string orderId) =>
            await GetAccessToken()
                    .Bind(_ => GetOrder(orderId))
                    .OnFailure(() => Log());

        public async Task<Result> OrderPlaced() =>
            await GetAccessToken()
                    .Bind(_ => AcceptOrder())
                    .Finally(result => result);

        public async Task<Result> OrderFailed() =>
            await GetAccessToken()
                    .Bind(_ => DenyOrder())
                    .Finally(result => result);

        private async Task<Result> AcceptOrder()
        {
            return Result.Success();
        }

        private async Task<Result> DenyOrder()
        {
            return Result.Success();
        }

        private async Task<Result> CancelOrder()
        {
            return Result.Success();
        }

        private async Task<Result<GetDetailsResponse>> GetOrder(string orderId)
        {
            orderId = "";
            var request = new HttpRequestMessage(HttpMethod.Get, $"{Urls.Orders}{orderId}");

            var httpResponse = await _httpClient.SendAsync(request).ConfigureAwait(false);

            var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            var response = JsonConvert.DeserializeObject<GetDetailsResponse>(body);

            return response;
        }

        private async Task<Result<string>> GetAccessToken()
        {
            var request = new TokenRequest
            {
                scope = "eats.order eats.store eats.store.orders.cancel eats.store.orders.read eats.store.status.write",
                grant_type = "client_credentials",
                client_id = _settings.UberClientId,
                client_secret = _settings.UberClientSecret
            };

            var httpResponse = await _httpLoginClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, Urls.Auth)).ConfigureAwait(false);
            
            var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            var response = JsonConvert.DeserializeObject<TokenResponse>(body);

            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", response.access_token);

            return Result.Success("asdf");
        }

        private async Task<Result<T>> SendRequest<T>(object request, string endpoint, HttpMethod method) where T : class
        {
            var httpResponse = await _httpClient.SendAsync(CreateHttpRequest(request, method, endpoint)).ConfigureAwait(false);

            if (!httpResponse.IsSuccessStatusCode)
            {
                return Result.Failure<T>(httpResponse.StatusCode.ToString());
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

        private void Log()
        {

        }
    }
}
