using Common;
using CSharpFunctionalExtensions;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Threading.Tasks;

namespace MrD
{
    public class MrDService
    {
        private readonly HttpClient _httpClient;
        private readonly Uri _notificationEndpoint;

        public MrDService(IHttpClientFactory clientFactory)
        {
            _httpClient = clientFactory.CreateClient(Constants.MrDClient);
        }

        public async Task<Result> OrderPlaced() =>
            await Login()
                    .Tap(() => UpdateNotification())
                    .Finally(result =>
                    {
                        Log();
                        return result;
                    });


        public async Task<Result> OrderFailed() =>
            await Login()
                    .Tap(() => UpdateNotification())
                    .Finally(result =>
                    {
                        Log();
                        return result;
                    });

        private async Task<Result> UpdateNotification()
        {
            var loginResult = await SendRequest(null, Urls.Notification, HttpMethod.Put).ConfigureAwait(false);
            return loginResult;
        }

        private async Task<Result> GetNotification()
        {
            var loginResult = await SendRequest(null, Urls.Notification, HttpMethod.Get).ConfigureAwait(false);
            return loginResult;
        }

        private async Task<Result> Login()
        {
            var loginResult = await SendRequest(null, Urls.Auth, HttpMethod.Post).ConfigureAwait(false);
            return loginResult;
        }

        private async Task CheckHealth()
        {
            var healthResult = await SendRequest(null, Urls.Health, HttpMethod.Get).ConfigureAwait(false);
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

        private void Log()
        {

        }
    }
}
