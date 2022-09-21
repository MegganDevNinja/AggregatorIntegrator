using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using PoS.Extensions;
using PoS.OHEICS;
using PoS.OHEICS.Order;
using PoS.OHEICS.Payment;
using PoS.OHEICS.Security;
using PoS.OHEICS.Store;
using static PoS.OHEICS.Store.StoreSearchRequest;

namespace PoS
{
	public class OHEICSService
	{
		private readonly ILogger _logger;
		private readonly HttpClient _httpClient;
		private readonly Settings _settings;
		private string _applicationId;
		private string _accessKey;

		protected OHEICSService() { }

		public OHEICSService(ILogger<OHEICSService> logger, IOptions<Settings> options, IHttpClientFactory httpClientFactory)
		{
			_logger = logger;
			_httpClient = httpClientFactory.CreateClient(Constants.OHEICSClient);
			_settings = options.Value;
			_applicationId = _settings.OHEICSApplicationId;
			_accessKey = _settings.OHEICSAccessKey;
		}

		public async Task<Result<MenuRootCategory>> GetMenu(string storeId) =>
			await StartSession()
					.Finally(res => GetMenuAndStartOrder(res.Value, storeId));

		public async Task<Result<Storelist[]>> GetStores() =>
			await StartSession()
					.Finally(res => StoreNameSearch(res.Value));
		
		public virtual async Task<Result> CreateOrder(AggregatorIntegrator.Contracts.Order order) =>
			await StartSession(order.Aggregator)
				.Map(session => (session, posOrder: order.AsPoSOrder()))
				//.Check(res => GetMenuAndStartOrder(res.session, res.posOrder))
				.Check(res => GetCategoryAndStartOrder(res.posOrder, res.session))
				.Check(res => GetBasketAddMultipleProducts(res.posOrder, res.session))
				.Check(res => CalculateTotal(res.session))
				.Check(res => PlaceOrder(res.session))
				.OnFailure(result => _logger.LogError(result))
				.Finally(result => result);

		private async Task<Result<Order>> PlaceOrder(Session session)
		{
			var endpointSetting = Endpoints.PlaceOrder;

			var request = new PlaceOrderRequest
			{
				session = CreateNextSession(session, endpointSetting),
				request = new PlaceOrderRequest.Request
				{
					FirstName = "Guest",
					ContactTelephonePrimary = "0123456789",
					ContactEmailPrimary = _settings.OHEICSContactEmail,
					LastName = "Order",
					ChannelPaymentMethodId = 219,
					OrderPayments = new PlaceOrderRequest.PaymentDto[]
					{
						new PlaceOrderRequest.PaymentDto
						{
						}
					}
				}
			};
			var placeOrderResponse = await SendRequest<PlaceOrderRequest, PlaceOrderResponse, Order>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);

			return placeOrderResponse;
		}

		private async Task<Result<Total>> CalculateTotal(Session session)
		{
			var endpointSetting = Endpoints.CalculateTotal;

			var request = new PlaceOrderRequest
			{
				session = CreateNextSession(session, endpointSetting),
				request = new PlaceOrderRequest.Request
				{
					ContactTelephonePrimary = "0123456789",
					LastName = "Order",
					FirstName = "Guest",
					ContactEmailPrimary = _settings.OHEICSContactEmail,
					DeliveryAddress = new PlaceOrderRequest.Deliveryaddress
					{
						PostCodeOrZip = "8001"
					}
				}
			};

			var calculateTotalResponseResult = await SendRequest(request, endpointSetting.UrlSuffix).ConfigureAwait(false);

			// use specific deserialization as calculate total response does not include a nested property for the data
			var calculateTotalResponse = JsonConvert.DeserializeObject<CalculateTotalResponse>(calculateTotalResponseResult.Value);

			if (calculateTotalResponse != null && !calculateTotalResponse.Body.IsSuccess)
			{
				var error = string.IsNullOrEmpty(calculateTotalResponse.Body.ErrorMessage) ? 
					string.IsNullOrEmpty(calculateTotalResponse.Body.POSResponse) ? "Unspecified error"
					: calculateTotalResponse.Body.POSResponse 
					: calculateTotalResponse.Body.ErrorMessage;
				return Result.Failure<Total>(error);
			}

			return new Total
			{
				Price = calculateTotalResponse != null ? (decimal)calculateTotalResponse.Body.TotalPrice : Decimal.Zero
			};
		}

		private async Task<Result<Basket>> GetBasketAddMultipleProducts(Contracts.Order order, Session session)
		{
			var endpointSetting = Endpoints.GetBasketAddMultipleProducts;
			var request = new GetBasketAddMultipleProductsRequest
			{
				session = CreateNextSession(session, endpointSetting),
				request = new GetBasketAddMultipleProductsRequest.RequestBody
				{
					BasketProductCollection = order.Items.Select(item => new GetBasketAddMultipleProductsRequest.Product()
					{
						ProductTypeId = item.ProductId,
						ContainerStateDTO = new GetBasketAddMultipleProductsRequest.Containerstatedto
						{
							Quantity = item.Quantity,
							ProductId = item.ProductId,
							ProductModifiers = item.Modifiers.Any() ? item.Modifiers.ToList().AsProductModifier() : null
						},
						Quantity = item.Quantity
					}).ToArray()
				}
			};
			var res =  await SendRequest<GetBasketAddMultipleProductsRequest, GetBasketResponse, Basket>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);
			return res;
		}

		private async Task<Result<MenuRootCategory>> GetMenuAndStartOrder(Session session, string storeId)
		{
			var endpointSetting = Endpoints.GetMenuAndStartOrder;

			var request = new GetMenuAndStartOrderRequest
			{
				session = CreateNextSession(session, endpointSetting),
				request = new GetMenuAndStartOrderRequest.RequestBody
				{
					Context = null!,
					CurrentMenuId = 0,
					StoreId = storeId,
					OrderClass = 1,
					FulfillmentTimeType = 1,
					OrderTime = DateTime.UtcNow,
					RemoveEmptyCategory = null!
				}
			};

			var getMenuResponse = await SendRequest<GetMenuAndStartOrderRequest, GetMenuAndStartOrderResponse, MenuRootCategory>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);
			
			return getMenuResponse;
		}

		private async Task<Result<MenuRootCategory>> GetCategoryAndStartOrder(Contracts.Order order, Session session)
		{
			var endpointSetting = Endpoints.GetCategoryAndStartOrder;

			var request = new GetCategoryAndStartOrderRequest
			{
				session = CreateNextSession(session, endpointSetting),
				request = new GetCategoryAndStartOrderRequest.RequestBody
				{
					FulfillmentTimeType = 2,
					OrderClass = 1,
					OrderTime = DateTime.UtcNow,
					StoreId = order.StoreId
				}
			};
			var getCategoryResponse = await SendRequest<GetCategoryAndStartOrderRequest, GetCategoryAndStartOrderResponse, MenuRootCategory>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);

			return getCategoryResponse;
		}

		private async Task<Result<Storelist[]>> StoreSearch(Session session)
		{
			var request = new StoreSearchRequest
			{
				session = CreateNextSession(session, Endpoints.StoreSearch),
				request = new StoreSearchRequest.Request
				{
					ClientOrderType = 128,
					OrderTime = DateTime.UtcNow,
					Address = new Address
					{
						Longitude = 1,
						Latitude = 1,
						AddressType = 3
					}
				}
			};

			return await SendRequest<StoreSearchRequest, StoreSearchResponse, Storelist[]>(request, Endpoints.StoreSearch.UrlSuffix);
		}

		private async Task<Result<Storelist[]>> StoreNameSearch(Session session)
		{
			var request = new StoreNameSearchRequest
			{
				session = CreateNextSession(session, Endpoints.StoreNameSearch),
				request = new StoreNameSearchRequest.Request()
			};

			return await SendRequest<StoreNameSearchRequest, StoreNameSearchResponse, Storelist[]>(request, Endpoints.StoreNameSearch.UrlSuffix);
		}

		private async Task<Result<Session>> StartSession(AggregatorIntegrator.Contracts.OrderAggregator? aggregator = null)
		{
			SetOHEICSAggregator(aggregator);
			var endpointSettings = Endpoints.StartSession;
			var timeStampToken = GetDateTimeToken;

			var request = new StartSessionRequest
			{
				Body = new StartSessionRequest.RequestBody
				{
					ApplicationId = _applicationId,
					CultureCode = _settings.OHEICSCultureCode,
					TimeStampToken = timeStampToken,
					Signature = CreateSignature(endpointSettings.ServiceName, endpointSettings.MethodName, timeStampToken)
				}
			};

			var sessionResponse = await SendRequest<StartSessionRequest, StartSessionResponse, Session>(request, Endpoints.StartSession.UrlSuffix).ConfigureAwait(false);

			return sessionResponse.IsFailure ? Result.Failure<Session>(sessionResponse.Error) : Result.Success(sessionResponse.Value);
		}

		private async Task<Result<string>> SendRequest(object request, string endpoint)
		{
			_logger.LogTrace($"Object to be sent over the wire to {endpoint}");
			_logger.LogTrace($"{ JsonConvert.SerializeObject(request)}");

			var httpResponse = await _httpClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, endpoint)).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			//File.WriteAllText($"c://temp//{Guid.NewGuid()}",body);

			_logger.LogInformation($"Response:{httpResponse.StatusCode}");
			_logger.LogInformation($"{body}");

			if (!httpResponse.IsSuccessStatusCode)
			{
				var error = JsonConvert.DeserializeObject<Error>(body);
				return Result.Failure<string>(error?.Message);
			}

			return Result.Success(body);
		}

		private async Task<Result<V>> SendRequest<T, U, V>(T request, string endpoint)
			where T : class
			where U : ResponseBase<V>
		{
			_logger.LogTrace($"Object to be sent over the wire to {endpoint}");
			_logger.LogTrace($"{ JsonConvert.SerializeObject(request)}");

			var httpResponse = await _httpClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, endpoint)).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
			//File.WriteAllText($"c://temp//{Guid.NewGuid()}", body);
			_logger.LogInformation($"Response:{httpResponse.StatusCode}");
			_logger.LogInformation($"{body}");

			var settings = new JsonSerializerSettings
			{
				ContractResolver = new GenericContractResolver<V>()
			};

			if (!httpResponse.IsSuccessStatusCode)
			{
				if (string.IsNullOrEmpty(body) && httpResponse.StatusCode == HttpStatusCode.InternalServerError)
				{
					return Result.Failure<V>(httpResponse.ReasonPhrase);
				}

				_logger.LogTrace(body);
				var error = JsonConvert.DeserializeObject<Error>(body, settings);
				return Result.Failure<V>(error?.Message);
			}

			var response = JsonConvert.DeserializeObject<U>(body, settings);

			if (response is not null && !response.Body.IsSuccess)
			{
				return Result.Failure<V>(!string.IsNullOrEmpty(response.Body.ErrorMessage) ? response.Body.ErrorMessage : response.Body.PoSResponse);
			}

			return Result.Success(response.Body.Data);
		}

		private Session CreateNextSession(Session session, Endpoint endpoint)
		{
			var timeStamp = GetDateTimeToken;
			return new Session()
			{
				ApplicationId = _applicationId,
				CultureCode = _settings.OHEICSCultureCode,
				SessionId = session.SessionId,
				TimeStampToken = timeStamp,
				Signature = CreateSignature(endpoint.ServiceName, endpoint.MethodName, timeStamp)
			};
		}

		private static string GetDateTimeToken => DateTime.UtcNow.ToString("O");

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

		public string CreateSignature(string serviceName, string methodName, string timeStampToken)
		{
			var hmacSha =
				new HMACSHA1(Convert.FromBase64String(_accessKey));
			var hashArray = hmacSha.ComputeHash(Encoding.ASCII.GetBytes($"{serviceName}{methodName}{timeStampToken}"));
			return Convert.ToHexString(hashArray);
		}

		private void SetOHEICSAggregator(AggregatorIntegrator.Contracts.OrderAggregator? aggregator)
		{
			switch (aggregator)
			{
				case AggregatorIntegrator.Contracts.OrderAggregator.Bolt:
					_applicationId = _settings.OHEICSBoltApplicationId;
					_accessKey = _settings.OHEICSBoltAccessKey;
					break;
				case AggregatorIntegrator.Contracts.OrderAggregator.MrD:
					_applicationId = _settings.OHEICSMrDApplicationId;
					_accessKey = _settings.OHEICSMrDAccessKey;
					break;
				case AggregatorIntegrator.Contracts.OrderAggregator.UberEats:
					_applicationId = _settings.OHEICSUberApplicationId;
					_accessKey = _settings.OHEICSUberAccessKey;
					break;
				default:
					break;
			}
		}
	}
}
