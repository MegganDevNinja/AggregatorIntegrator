using Common;
using CSharpFunctionalExtensions;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Threading.Tasks;
using UberEats.Auth;

namespace UberEats
{
    public class UberEatsService
    {
        private readonly HttpClient _httpLoginClient;
        private readonly HttpClient _httpClient;
        private readonly Uri _href;
        private string _bearerToken;

        public UberEatsService(IHttpClientFactory clientFactory)
        {
            _httpLoginClient = clientFactory.CreateClient(Constants.UberEatsLogin);
            _httpClient = clientFactory.CreateClient(Constants.UberEatsClient);
        }

        public async Task<Result> GetOrderDetails(string orderId) =>
            await GetAccessToken()
                    .Tap(() => GetOrder(orderId))
                    .Finally(result => result);

        public async Task<Result> OrderPlaced() =>
            await GetAccessToken()
                    .Tap(() => AcceptOrder())
                    .Finally(result => result);

        public async Task<Result> OrderFailed() =>
            await GetAccessToken()
                    .Tap(() => DenyOrder())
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

        private async Task<Result> GetOrder(string orderId)
        {
            var getOrderResult = await SendRequest(null, $"{Urls.Orders}{orderId}", HttpMethod.Get).ConfigureAwait(false);
            return Result.Success();
        }

        private async Task<Result> GetAccessToken()
        {
            var request = new TokenRequest
            {
                scope = "eats.store",
                grant_type = "client_credentials"
            };

            var httpResponse = await _httpLoginClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, Urls.Auth)).ConfigureAwait(false);

            var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            return Result.Success();
        }

        private async Task<Result<string>> SendRequest(object request, string endpoint, HttpMethod method)
        {
            var httpResponse = await _httpClient.SendAsync(CreateHttpRequest(request, method, endpoint)).ConfigureAwait(false);

            var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!httpResponse.IsSuccessStatusCode)
            {
                return Result.Failure<string>(httpResponse.StatusCode.ToString());
            }

            return Result.Success(body);
        }

        private static HttpRequestMessage CreateHttpRequest<T>(T request, HttpMethod method, string url) where T : class
        {
            var httpRequest = new HttpRequestMessage(method, url);
            var content = new StringContent(JsonConvert.SerializeObject(request), Encoding.UTF8, MediaTypeNames.Application.Json);
            httpRequest.Content = content;
            return httpRequest;
        }
    }
}
