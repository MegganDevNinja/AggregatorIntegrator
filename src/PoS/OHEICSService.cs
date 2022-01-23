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
        }

        public async Task<Result> CreateOrder() =>
            await StartSession()
                //.Tap(() => GetMenuAndStartOrder())
                .Tap(() => GetCategoryAndStartOrder())
                .Tap(() => GetBasketAddProduct())
                .Tap(() => CalculateTotal())
                .Tap(() => PlaceOrder())
                .OnFailure(result => Log(result))
                .Finally(async result => {
                    await EndSession();
                    return result; }
                );        

        private async Task<Result<Order>> PlaceOrder()
        {
            var request = new PlaceOrderRequest
            {
                session = _session,
                request = new PlaceOrderRequest.Request
                {
                    ContactTelephonePrimary = "1111111111",
                    LastName = "teststing",
                    OrderPayments = new PlaceOrderRequest.PaymentDto[]
                    {
                        new PlaceOrderRequest.PaymentDto
                        {

                        }
                    }
                }
            };
            var placeOrderResponse = await SendRequest<PlaceOrderRequest, PlaceOrderResponse, Order>(request, Urls.PlaceOrder).ConfigureAwait(false);

            return placeOrderResponse;
        }

        private async Task<Result<Total>> CalculateTotal()
        {
            var request = new PlaceOrderRequest
            {
                session = _session,
                request = new PlaceOrderRequest.Request
                {
                    BillingAddress = new PlaceOrderRequest.Billingaddress
                    {
                        AddressType = 5,
                        StreetName = "NA",
                        TownCity = "NA"
                    },
                    ContactEmailPrimary = "test@test.com",
                    ContactTelephonePrimary = "1234567890",
                    DeliveryAddress = new PlaceOrderRequest.Deliveryaddress
                    {
                        AddressType = 5,
                        StreetName = "NA",
                        TownCity = "NA"
                    },
                    FirstName = "asdf",
                    LastName = "adfs",
                    IsCallbackRequired = false,
                    OrderStatusTrackerEnabled = false,
                    CalculateTaxFromPOS = true
                }
            };
            //var calculateTotalResponse = await SendRequest<PlaceOrderRequest, CalculateTotalResponse, Total>(request, Urls.CalculateTotal, true).ConfigureAwait(false);
            var calculateTotalResponseResult = await SendRequest(request, Urls.CalculateTotal).ConfigureAwait(false);
            // use specific deserialization as calculate total response does not include a nested property for the data
            var calculateTotalResponse = JsonConvert.DeserializeObject<CalculateTotalResponse>(calculateTotalResponseResult.Value);

            if (!calculateTotalResponse.Body.IsSuccess) // returns false, but did succeed???
            {
                return Result.Failure<Total>(calculateTotalResponse.Body.ErrorMessage);
            }

            return new Total { Price = (decimal)calculateTotalResponse.Body.TotalPrice };
        }

        private async Task<Result<Basket>> GetBasketAddProduct()
        {
            var request = new GetBasketAddProductRequest
            {
                session = _session,
                request = new GetBasketAddProductRequest.RequestBody
                {
                    Quantity = 1,
                    ProductTypeId = 26384,
                    ContainerStateDTO = new GetBasketAddProductRequest.Containerstatedto
                    {
                        ProductId = 26384,
                        Quantity = 3
                    }
                }
            };
            var getBasketResponse = await SendRequest<GetBasketAddProductRequest, GetBasketResponse, Basket>(request, Urls.GetBasketAddProduct).ConfigureAwait(false);

            return getBasketResponse;
        }

        private async Task<Result<Menu>> GetMenuAndStartOrder()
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

            var getMenuResponse = await SendRequest<GetMenuAndStartOrderRequest, GetMenuAndStartOrderResponse, Menu>(request, Urls.GetMenuAndStartOrder).ConfigureAwait(false);

            return getMenuResponse;
        }

        private async Task<Result<MenuRootCategory>> GetCategoryAndStartOrder()
        {
            var request = new GetCategoryAndStartOrderRequest
            {
                session = _session,
                request = new GetCategoryAndStartOrderRequest.RequestBody
                {
                    FulfillmentTimeType = 2,
                    OrderClass = 1,
                    OrderTime = System.DateTime.Now,
                    RemoveEmptyCategory = null,
                    StoreId = "1344"
                }
            };
            var getCategoryResponse = await SendRequest<GetCategoryAndStartOrderRequest, GetCategoryAndStartOrderResponse, MenuRootCategory>(request, Urls.GetCategoryAndStartOrder).ConfigureAwait(false);

            return getCategoryResponse;
        }

        private async Task EndSession()
        {

        }

        private async Task<Result> StartSession()
        {
            var request = new StartSessionRequest
            {
                Body = new StartSessionRequest.RequestBody
                {
                    ApplicationId = _settings.OHEICSApplicationId,
                    CultureCode = _settings.OHEICSCultureCode
                }
            };

            var sessionResponse = await SendRequest<StartSessionRequest, StartSessionResponse, Session>(request, Urls.StartSession).ConfigureAwait(false);

            if (sessionResponse.IsFailure)
            {
                // throw? handle in ctor? Stop?
                return Result.Failure("");
            }

            _session = sessionResponse.Value;

            return Result.Success();
        }

        private async Task<Result<string>> SendRequest(object request, string endpoint)
        {
            var httpResponse = await _httpClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, endpoint)).ConfigureAwait(false);

            var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!httpResponse.IsSuccessStatusCode)
            {
                var error = JsonConvert.DeserializeObject<Error>(body);
                return Result.Failure<string>(error.Message);
            }

            return Result.Success(body);
        }

        private async Task<Result<V>> SendRequest<T, U, V>(T request, string endpoint) 
            where T : class
            where U : ResponseBase<V>
        {
            var httpResponse = await _httpClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, endpoint)).ConfigureAwait(false);

            var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            var settings = new JsonSerializerSettings { ContractResolver = new GenericContractResolver<V>() };

            if (!httpResponse.IsSuccessStatusCode)
            {
                var error = JsonConvert.DeserializeObject<Error>(body, settings);
                return Result.Failure<V>(error.Message);
            }

            var response = JsonConvert.DeserializeObject<U>(body, settings);

            if (!response.Body.IsSuccess)
            {
                var error = JsonConvert.DeserializeObject<OHEICSError>(body, settings);
                return Result.Failure<V>(response.Body.ErrorMessage);
            }

            return Result.Success(response.Body.Data);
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
