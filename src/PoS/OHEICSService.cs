using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using PoS.OHEICS;
using PoS.OHEICS.Order;
using PoS.OHEICS.Payment;
using PoS.OHEICS.Security;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Threading.Tasks;

namespace PoS
{
    public class OHEICSService
    {
        private readonly HttpClient _httpClient;
        private readonly Settings _settings;
        private Session _session;

        public OHEICSService(IOptions<Settings> options, IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient(Constants.OHEICSClient);
            _settings = options.Value;

            StartSession().Wait();
        }

        public async Task<Result> CreateOrder() =>
            await GetMenuAndStartOrder()
                .Tap(() => GetBasketAddProduct())
                .Tap(() => CalculateTotal())
                .Tap(() => PlaceOrder())
                .OnFailure(result => Log(result))
                .Finally(result => {
                    EndSession();
                    return result; }
                );        

        private async Task<Result<PlaceOrderResponse>> PlaceOrder()
        {
            var request = new PlaceOrderRequest();
            var placeOrderResponse = await SendRequest<PlaceOrderRequest, PlaceOrderResponse>(request, Urls.PlaceOrder).ConfigureAwait(false);

            return placeOrderResponse;
        }

        private async Task<Result<CalculateTotalResponse>> CalculateTotal()
        {
            var request = new PlaceOrderRequest();
            var calculateTotalResponse = await SendRequest<PlaceOrderRequest, CalculateTotalResponse>(request, Urls.CalculateTotal).ConfigureAwait(false);

            return calculateTotalResponse;
        }

        private async Task<Result<GetBasketResponse>> GetBasketAddProduct()
        {
            var request = new GetBasketAddProductRequest();
            var getBasketResponse = await SendRequest<GetBasketAddProductRequest, GetBasketResponse>(request, Urls.GetBasketAddProduct).ConfigureAwait(false);

            return getBasketResponse;
        }



        private async Task<Result<GetMenuAndStartOrderResponse>> GetMenuAndStartOrder()
        {
            var request = new GetMenuAndStartOrderRequest
            {
                session = _session,
                request = new GetMenuAndStartOrderRequest.RequestBody
                {
                    Context = null,
                    CurrentMenuId = 73,
                    StoreId = "1344",
                    //StoreId = "1198",
                    OrderClass = 1,
                    FulfillmentTimeType = 1,
                    OrderTime = System.DateTime.Now,
                    RemoveEmptyCategory = null
                }
            };

            var getMenuResponse = await SendRequest<GetMenuAndStartOrderRequest, GetMenuAndStartOrderResponse>(request, Urls.GetMenuAndStartOrder).ConfigureAwait(false);

            return getMenuResponse;
        }

        private async Task EndSession()
        {

        }

        private async Task StartSession()
        {
            var request = new StartSessionRequest
            {
                Body = new StartSessionRequest.RequestBody
                {
                    ApplicationId = _settings.OHEICSApplicationId,
                    CultureCode = _settings.OHEICSCultureCode
                }
            };

            var sessionResponse = await SendRequest<StartSessionRequest, StartSessionResponse>(request, Urls.StartSession).ConfigureAwait(false);

            if (sessionResponse.IsFailure || !sessionResponse.Value.Body.IsSuccess)
            {
                // throw? handle in ctor? Stop?
            }

            _session = sessionResponse.Value.Body.Session;
        }

        private async Task<Result<U>> SendRequest<T, U>(T request, string endpoint) 
            where T : class
            where U : class
        {
            var response = await _httpClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, endpoint)).ConfigureAwait(false);

            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var error = JsonConvert.DeserializeObject<Error>(body);
                return Result.Failure<U>(error.Message);
            }

            return Result.Success(JsonConvert.DeserializeObject<U>(body));
        }

        private static HttpRequestMessage CreateHttpRequest<T>(T request, HttpMethod method, string url) where T : class
        {
            var httpRequest = new HttpRequestMessage(method, url);
            var microsoftDateFormatSettings = new JsonSerializerSettings
            {
                DateFormatHandling = DateFormatHandling.MicrosoftDateFormat
            };
            var content = new StringContent(JsonConvert.SerializeObject(request, microsoftDateFormatSettings), Encoding.UTF8, MediaTypeNames.Application.Json);
            httpRequest.Content = content;
            return httpRequest;
        }

        private void Log(string result)
        {

        }
    }
}
