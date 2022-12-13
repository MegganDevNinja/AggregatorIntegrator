using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using NServiceBus;
using PoS.Extensions;
using PoS.OHEICS;
using PoS.OHEICS.Order;
using PoS.OHEICS.Payment;
using PoS.OHEICS.Security;
using PoS.OHEICS.Store;
using static PoS.OHEICS.Store.StoreSearchRequest;
using Order = PoS.OHEICS.Payment.Order;

namespace PoS
{
	public class OHEICSService
	{
		private readonly ILogger _logger;
		private readonly HttpClient _httpClient;
		private readonly Settings _settings;
		private string _applicationId = String.Empty;
		private string _accessKey = String.Empty;
		private readonly string OheicsCultureCode = "en-US";

		public OHEICSService(ILogger<OHEICSService> logger, IOptions<Settings> options, IHttpClientFactory httpClientFactory)
		{
			_logger = logger;
			_httpClient = httpClientFactory.CreateClient(Constants.OHEICSClient);
			_settings = options.Value;
		}

		public async Task<Result<MenuRootCategory>> GetMenu(string storeId, OrderAggregator aggregator) =>
			await StartSession(aggregator)
					.Finally(res => GetMenuAndStartOrder(res.Value, storeId));

		public async Task<Result<Storelist[]>> GetStores(OrderAggregator aggregator) =>
			await StartSession(aggregator)
					.TapError(r => _logger.LogError($"{r} for {aggregator}"))
					.Bind(r => StoreNameSearch(r));

		public virtual async Task<Result> CreateOrder(AggregatorIntegrator.Contracts.Order order) =>
			await StartSession(order.Aggregator)
				.Map(session => (session, posOrder: order.AsPoSOrder()))
			.Check(res => ResetSessionOrderDetails(res.session))
			.Check(res => GetCategoryAndStartOrder(res.posOrder, res.session))
				//.Check(res => GetMenuAndStartOrder(res.session, order.StoreId))
				.Check(res => GetBasket(res.session))
				.Check(res => GetBasketAddProducts(res.posOrder, res.session))
				.Check(res => GetBasket(res.session))
				.Check(res => GetPaymentOptions(res.session))
				//.Check(res => GetBasketAddMultipleProducts(res.posOrder, res.session))
				//.Check(res => CalculateTotal(res.session))
				.Check(res => PlaceOrder(res.session))
				.TapError(result => _logger.LogError(result))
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
					ContactEmailPrimary = _settings.OheicsSettings.ContactEmail,
					LastName = "Order",
					ChannelPaymentMethodId = 300,
					CalculateTaxFromPOS = true,
					DeliveryAddress = new PlaceOrderRequest.Deliveryaddress
					{
						AddressType = 5,
						PostCodeOrZip = "8001",
						StreetName = "n/a",
						TownCity = "n/a"

					},
					OrderGeneralNotes = "",
					OrderName = "",
					OrderPayments = new PlaceOrderRequest.PaymentDto[]
					{

						new PlaceOrderRequest.PaymentDto
						{
							Amount = 33.90M,
							PaymentMethodType = 1
						}
					},
					Title = 1,
					ReasonCode = "Future Order Custom",
					PlaceOrderAttributes = new PlaceOrderRequest.PlaceOrderAttribute[] 
					{
						new PlaceOrderRequest.PlaceOrderAttribute
						{
							Key = "ASAP", 
							KeyValueId = -1, 
							Value = true
						}
					}
				}
			};
			var placeOrderResponse = await SendRequest<PlaceOrderRequest, PlaceOrderResponse, Order>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);

			return placeOrderResponse;
		}

		private async Task<Result> ResetSessionOrderDetails(Session session)
		{
			var endpointSettings = Endpoints.ResetSessionOrderDetails;
			var request = new ResetSessionOrderDetailsRequest()
			{
				session = CreateNextSession(session, endpointSettings),
				request = new ResetSessionOrderDetailsRequest.RequestBody()
				{
					Context = null
				}
			};

			return await SendRequest<ResetSessionOrderDetailsRequest, ResetSessionOrderDetailsResponse, ResponseBody>(request, endpointSettings.UrlSuffix).ConfigureAwait(false);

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
					ContactEmailPrimary = _settings.OheicsSettings.ContactEmail,
					CalculateTaxFromPOS = true,
					DeliveryAddress = new PlaceOrderRequest.Deliveryaddress
					{
						StreetName = "N/A",
						TownCity = "N/A",
						PostCodeOrZip = "8001",
						AddressType = 5
					},
					BillingAddress = new PlaceOrderRequest.Billingaddress
					{
						StreetName = "N/A",
						TownCity = "N/A",
						PostCodeOrZip = "8001",
						AddressType = 5
					}
				}
			};

			var calculateTotalResponseResult = await SendRequest(request, endpointSetting.UrlSuffix).ConfigureAwait(false);

			var calculateTotalResponse = JsonConvert.DeserializeObject<CalculateTotalResponse>(calculateTotalResponseResult.Value);

			if (calculateTotalResponse != null && !calculateTotalResponse.Body.IsSuccess)
			{
				var error = string.IsNullOrEmpty(calculateTotalResponse.Body.ErrorMessage) ?
					string.IsNullOrEmpty(calculateTotalResponse.Body.POSResponse) ? "Calculate Total Response body is empty"
					: calculateTotalResponse.Body.POSResponse
					: calculateTotalResponse.Body.ErrorMessage;
				return Result.Failure<Total>(error);
			}

			return new Total
			{
				Price = calculateTotalResponse != null ? (decimal)calculateTotalResponse.Body.TotalPrice : Decimal.Zero
			};
		}

		private async Task<Result<PaymentOptions>> GetPaymentOptions(Session session)
		{
			var endpointSetting = Endpoints.GetPaymentOptions;
			var request = new GetPaymentOptionsRequest
			{
				session = CreateNextSession(session, endpointSetting),
				request = new GetPaymentOptionsRequest.Request
				{
					Context = null!
				}
			};

			return await SendRequest<GetPaymentOptionsRequest, GetPaymentOptionsResponse, PaymentOptions>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);

		}
		private async Task<Result<Basket>> GetBasket(Session session)
		{
			var endpointSetting = Endpoints.GetBasket;
			var request = new GetBasketRequest
			{
				session = CreateNextSession(session, endpointSetting),
				request = new GetBasketRequest.RequestBody
				{
					Context = null!,
					IsDiscountProcessingRequired = false,
					PaymentDetails = null!
				}
			};

			return await SendRequest<GetBasketRequest, GetBasketResponse, Basket>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);
		}

		private async Task<Result<Basket>> GetBasketAddProducts(Contracts.Order order, Session session)
		{
			var endpointSetting = Endpoints.GetBasketAddProduct;
			var request = new GetBasketAddProductRequest
			{
				session = CreateNextSession(session, endpointSetting),
				request = new GetBasketAddProductRequest.RequestBody
				{
					ContainerStateDTO = new GetBasketAddProductRequest.Containerstatedto
					{
						ProductId = 26704,
						Quantity = 1
					},
					ProductTypeId = 26704,
					Quantity = 1
				}
			};

			return await SendRequest<GetBasketAddProductRequest, GetBasketResponse, Basket>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);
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
						IsDiscountProcessingRequired = false,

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
			var res = await SendRequest<GetBasketAddMultipleProductsRequest, GetBasketResponse, Basket>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);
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
					OrderClass = 2,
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
					FulfillmentTimeType = 1,
					OrderClass = 2,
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

		private async Task<Result<Session>> StartSession(OrderAggregator? aggregator)
		{
			_logger.LogDebug($"Start Session{System.Threading.Thread.CurrentThread.ManagedThreadId}");
			SetOHEICSAggregator(aggregator);
			var endpointSettings = Endpoints.StartSession;
			var timeStampToken = GetDateTimeToken;

			var request = new StartSessionRequest
			{
				Body = new StartSessionRequest.RequestBody
				{
					ApplicationId = _applicationId,
					CultureCode = OheicsCultureCode,
					TimeStampToken = timeStampToken,
					Signature = CreateSignature(endpointSettings.ServiceName, endpointSettings.MethodName, timeStampToken)
				}
			};

			var sessionResponse = await SendRequest<StartSessionRequest, StartSessionResponse, Session>(request, Endpoints.StartSession.UrlSuffix).ConfigureAwait(false);

			return sessionResponse.IsFailure ? Result.Failure<Session>(sessionResponse.Error) : Result.Success(sessionResponse.Value);
		}

		private async Task<Result<string>> SendRequest(object request, string endpoint)
		{
			_logger.LogDebug($"Object to be sent over the wire to {endpoint}");
			_logger.LogTrace($"Sent to:{endpoint} : {JsonConvert.SerializeObject(request)}");

			var httpResponse = await _httpClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, endpoint)).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			_logger.LogDebug($"Response:{httpResponse.StatusCode}");
			if (body.Length < 4000)
			{
				_logger.LogTrace($"Response from:{endpoint} = {body}");
			}


			if (!httpResponse.IsSuccessStatusCode)
			{
				var error = JsonConvert.DeserializeObject<Error>(body);
				return Result.Failure<string>(error?.Message);
			}

			return Result.Success(body);
		}

		private async Task<Result<ResponseBodyType>> SendRequest<RequestType, ResponseType, ResponseBodyType>(RequestType request, string endpoint)
			where RequestType : class
			where ResponseType : ResponseBase<ResponseBodyType>
		{
			_logger.LogDebug($"Object to be sent over the wire to {endpoint}");
			_logger.LogTrace($"Sent to:{endpoint} : {JsonConvert.SerializeObject(request)}");

			var httpResponse = await _httpClient.SendAsync(CreateHttpRequest(request, HttpMethod.Post, endpoint)).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			_logger.LogDebug($"Response:{httpResponse.StatusCode}");
			if (body.Length < 4000)
			{
				_logger.LogTrace($"Response from:{endpoint} = {body}");
			}

			var settings = new JsonSerializerSettings
			{
				ContractResolver = new GenericContractResolver<ResponseBodyType>()
			};

			if (!httpResponse.IsSuccessStatusCode)
			{
				if (string.IsNullOrEmpty(body) && httpResponse.StatusCode == HttpStatusCode.InternalServerError)
				{
					return Result.Failure<ResponseBodyType>(httpResponse.ReasonPhrase);
				}

				_logger.LogTrace(body);
				var error = JsonConvert.DeserializeObject<Error>(body, settings);
				return Result.Failure<ResponseBodyType>(error?.Message);
			}

			var response = JsonConvert.DeserializeObject<ResponseType>(body, settings);

			if (response is not null && !response.Body.IsSuccess)
			{
				return Result.Failure<ResponseBodyType>(!string.IsNullOrEmpty(response.Body.ErrorMessage) ? response.Body.ErrorMessage : "No error message");
			}

			return Result.Success(response.Body.Data);
		}

		private Session CreateNextSession(Session session, Endpoint endpoint)
		{
			var timeStamp = GetDateTimeToken;
			return new Session()
			{
				ApplicationId = _applicationId,
				CultureCode = OheicsCultureCode,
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
					_applicationId = _settings.OheicsSettings.BoltApplicationId;
					_accessKey = _settings.OheicsSettings.BoltAccessKey;
					break;
				case AggregatorIntegrator.Contracts.OrderAggregator.MrD:
					_applicationId = _settings.OheicsSettings.MrDApplicationId;
					_accessKey = _settings.OheicsSettings.MrDAccessKey;
					break;
				case AggregatorIntegrator.Contracts.OrderAggregator.UberEats:
					_applicationId = _settings.OheicsSettings.UberApplicationId;
					_accessKey = _settings.OheicsSettings.UberAccessKey;
					break;
				default:
					break;
			}
		}
	}
}
