using System;
using System.Collections.Generic;
using System.Linq;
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
using PoS.Extensions;
using PoS.OHEICS;
using PoS.OHEICS.Configuration;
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

		public async Task<Result<string>> GetMenuId(string storeId, OrderAggregator aggregator) =>
			await StartSession(aggregator)
			.Finally(res => GetMenuId(res.Value, storeId));

		public async Task<Result<Storelist[]>> GetStores(OrderAggregator aggregator) =>
			await StartSession(aggregator)
					.TapError(r => _logger.LogError($"{r} for {aggregator}"))
					.Bind(r => StoreNameSearch(r));

		public async Task<Result<Storelist[]>> GetStoresAvailability(OrderAggregator orderAggregator) =>
			await StartSession(orderAggregator)
			.TapError(result => _logger.LogError(result))
			.Finally(result => StoreSearch(result.Value, nameof(OrderType.Delivery)));

		public virtual async Task<Result<(string sessionId, float basketTotal, int paymentOptionsId, string orderId)>> CreateOrder(AggregatorIntegrator.Contracts.Order order, OrderPaymentOption orderPaymentOption = OrderPaymentOption.Cash) =>
			await StartSession(order.Aggregator)
			.Check(session => StoreSearch(session, order.OrderType))
			.Check(session => ResetSessionOrderDetails(session))
			.Check(session => GetCategoryAndStartOrder(order.AsPoSOrder().Value, session))
			.Check(session => GetStoreOrderOptions(session, order.StoreId))
			.Map(async session => 
			{
				var basket = await GetBasketAddMultipleProducts(order.AsPoSOrder().Value, session);
				if(basket.IsFailure)
				{
					_logger.LogError(basket.Error);
					return Result.Failure<(string, float, int, string)>(basket.Error);
				}

				var availablePaymentOptions = await GetAvailablePaymentOptions(session);
				if(availablePaymentOptions.IsFailure)
				{
					_logger.LogError(availablePaymentOptions.Error);
					return Result.Failure<(string, float, int, string)>(availablePaymentOptions.Error);
				}

				var paymentOption = GetPaymentOption(order.Aggregator, orderPaymentOption, availablePaymentOptions.Value);

				var orderId = OrderExtensions.GetOrderId(order.Id, order.DisplayId);
				return (session.SessionId, basket.Value.BasketTotal, paymentOption, orderId);
			})
			.TapError(result => _logger.LogError(result))
			.MapTry(result => (sessionId: result.Value.Item1, basketTotal: result.Value.Item2, paymentOptionsId: result.Value.Item3, orderId: result.Value.Item4));

		public async Task<Result<PlaceOrderResponse>> PlaceOrder(string sessionId, float basketTotal, string orderNumber, int paymentOptionsId, OrderAggregator aggregator)
		{
			SetOHEICSAggregator(aggregator);
			
			var endpointSetting = Endpoints.PlaceOrder;

			var request = new PlaceOrderRequest
			{
				session = CreateNextSession(sessionId, endpointSetting),
				request = new PlaceOrderRequest.Request
				{
					FirstName = string.Empty,
					ContactTelephonePrimary = "01111",
					ContactEmailPrimary = _settings.OheicsSettings.ContactEmail,
					LastName = orderNumber,
					ChannelPaymentMethodId = paymentOptionsId,
					CalculateTaxFromPOS = true,
					DeliveryAddress = new PlaceOrderRequest.Deliveryaddress
					{
						AddressId = 0,
						AddressType = 5,
						PostCodeOrZip = "8001",
						StreetName = "street name",
						TownCity = "Cape Town",
						Latitude = 0,
						Longitude = 0,

					},
					OrderGeneralNotes = string.Empty,
					OrderName = string.Empty,
					OrderPayments = new PlaceOrderRequest.PaymentDto[]
					{

						new PlaceOrderRequest.PaymentDto
						{
							Amount = Convert.ToDecimal(basketTotal),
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

			_logger.LogDebug($"Object to be sent over the wire to {endpointSetting.UrlSuffix}");
			_logger.LogTrace($"Sent to:{endpointSetting.UrlSuffix} : {JsonConvert.SerializeObject(request)}");
			var placeOrderResponse = await SendRequest<PlaceOrderResponse, PoS.OHEICS.Payment.Order>(CreateHttpRequest<PlaceOrderRequest>(request, HttpMethod.Post, endpointSetting.UrlSuffix));

			return placeOrderResponse;
		}

		private async Task<Result> GetProductsByCategory(Session session)
		{
			var endpointSettings = Endpoints.GetProductsByCategory;
			var request = new GetProductsByCategoryRequest
			{
				session = CreateNextSession(session.SessionId, endpointSettings),
				request = new GetProductsByCategoryRequest.RequestBody
				{
					Context = null,
					CategoryId = 3001
				}
			};

			return await SendRequest<GetProductsByCategoryRequest, GetProductsByCategoryResponse, ResponseBody>(request, endpointSettings.UrlSuffix).ConfigureAwait(false);

		}

		private async Task<Result> GetStoreOrderOptions(Session session, string storeId)
		{
			var endpointSettings = Endpoints.GetStoreOrderOptions;
			var request = new GetStoreOrderOptionsRequest
			{
				session = CreateNextSession(session.SessionId, endpointSettings),
				request = new GetStoreOrderOptionsRequest.RequestBody
				{
					Context = null,
					OrderClass = 2,
					OrderTime = DateTime.UtcNow,
					SkipStoreSelection = false,
					StoreId = Convert.ToInt32(storeId),
					UseStoreAddressLocalisationConfiguration = false,
					UseStoreLocalTime = true
				}
			};

			return await SendRequest<GetStoreOrderOptionsRequest, GetStoreOrderOptionsResponse, ResponseBody>(request, endpointSettings.UrlSuffix).ConfigureAwait(false);

		}

		private async Task<Result> GetClientOrderTypes(Session session)
		{
			var endpointSettings = Endpoints.GetClientOrderTypes;
			var request = new GetClientOrderTypesRequest
			{
				session = CreateNextSession(session.SessionId, endpointSettings),
			};

			return await SendRequest<GetClientOrderTypesRequest, GetClientOrderTypesResponse, ResponseBody>(request, endpointSettings.UrlSuffix).ConfigureAwait(false);
		}

		private async Task<Result> GetLocalisationConfiguration(Session session, int addressCategory, int orderClass)
		{
			var endpointSettings = Endpoints.GetLocalisationConfiguration;
			var request = new GetLocalisationConfigurationsRequest
			{
				session = CreateNextSession(session.SessionId, endpointSettings),
				request = new GetLocalisationConfigurationsRequest.RequestBody
				{
					Context = null,
					AddressCategory = addressCategory,
					OrderClass = orderClass
				}
			};

			return await SendRequest<GetLocalisationConfigurationsRequest, GetLocalisationConfigurationsResponse, ResponseBody>(request, endpointSettings.UrlSuffix).ConfigureAwait(false);

		}


		private async Task<Result> GetProductByProductId(Session session)
		{
			var endpointSettings = Endpoints.GetProductByProductId;
			var request = new GetProductByProductIdRequest
			{
				session = CreateNextSession(session.SessionId, endpointSettings),
				request = new GetProductByProductIdRequest.RequestBody
				{
					Context = null,
					ProductId = 26704
				}
			};

			return await SendRequest<GetProductByProductIdRequest, GetProductByProductIdResponse, ResponseBody>(request, endpointSettings.UrlSuffix).ConfigureAwait(false);
		}

		private async Task<Result> GetProductUpSellsByProductId(Session session)
		{
			var endpointSettings = Endpoints.GetProductUpSellsByProductId;
			var request = new GetProductUpSellsByProductIdRequest
			{
				session = CreateNextSession(session.SessionId, endpointSettings),
				request = new GetProductUpSellsByProductIdRequest.RequestBody
				{
					Context = null,
					ProductId = 26704,
					StoreId = 2330
				}
			};

			return await SendRequest<GetProductUpSellsByProductIdRequest, GetProductUpSellsByProductIdResponse, ResponseBody>(request, endpointSettings.UrlSuffix).ConfigureAwait(false);
		}

		private async Task<Result> ResetSessionOrderDetails(Session session)
		{
			var endpointSettings = Endpoints.ResetSessionOrderDetails;
			var request = new ResetSessionOrderDetailsRequest();

			try
			{
				request = new ResetSessionOrderDetailsRequest()
				{
					session = CreateNextSession(session.SessionId, endpointSettings),
					request = new ResetSessionOrderDetailsRequest.RequestBody()
					{
						Context = null
					}
				};
			}
			catch(Exception ex)
			{
				return Result.Failure($"Error creating ResetSessionOrderDetails:{ex.Message}");
			}

			return await SendRequest<ResetSessionOrderDetailsRequest, ResetSessionOrderDetailsResponse, ResponseBody>(request, endpointSettings.UrlSuffix).ConfigureAwait(false);

		}

		private async Task<Result<Total>> CalculateTotal(Session session)
		{
			var endpointSetting = Endpoints.CalculateTotal;

			var request = new PlaceOrderRequest
			{
				session = CreateNextSession(session.SessionId, endpointSetting),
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

		private async Task<Result<List<PaymentMethodsAvailable>>> GetAvailablePaymentOptions(Session session)
		{
			
			var endpointSetting = Endpoints.GetPaymentOptions;
			var request = new GetPaymentOptionsRequest
			{
				session = CreateNextSession(session.SessionId, endpointSetting),
				request = new GetPaymentOptionsRequest.Request
				{
					Context = null!
				}
			};

			var paymentOptionsResponse = await SendRequest<GetPaymentOptionsRequest, GetPaymentOptionsResponse, List<PaymentMethodsAvailable>>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);

			if (!paymentOptionsResponse.IsSuccess)
			{
				return Result.Failure<List<PaymentMethodsAvailable>>("Failed to retrieve payment options.");
			}

			return paymentOptionsResponse;
		}

		private int GetPaymentOption(OrderAggregator orderAggregator, OrderPaymentOption orderPaymentOption, List<PaymentMethodsAvailable> availablePaymentOptions)
		{
			return orderAggregator switch
			{
				OrderAggregator.Kiosk => orderPaymentOption == OrderPaymentOption.Cash ? availablePaymentOptions.FirstOrDefault(x => x.ChannelPaymentMethodId == Constants.KioskCashPaymentOption).ChannelPaymentMethodId
																: availablePaymentOptions[0].ChannelPaymentMethodId,
				_ => availablePaymentOptions[0].ChannelPaymentMethodId,
			};
		}
		private async Task<Result<Basket>> GetBasket(Session session)
		{
			var endpointSetting = Endpoints.GetBasket;
			var request = new GetBasketRequest
			{
				session = CreateNextSession(session.SessionId, endpointSetting),
				request = new GetBasketRequest.RequestBody
				{
					Context = null!,
					IsDiscountProcessingRequired = false,
					PaymentDetails = null!
				}
			};

			return await SendRequest<GetBasketRequest, GetBasketResponse, Basket>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);
		}

		private async Task<Result<Basket>> GetBasketAddProduct(Contracts.Order order, Session session)
		{
			var endpointSetting = Endpoints.GetBasketAddProduct;
			var request = new GetBasketAddProductRequest
			{
				session = CreateNextSession(session.SessionId, endpointSetting),
				request = new GetBasketAddProductRequest.RequestBody
				{
					ContainerStateDTO = new GetBasketAddProductRequest.Containerstatedto
					{
						ProductId = 26704,
						Quantity = 1,
						ProductModifiers = new GetBasketAddProductRequest.Containerstatedto[] { }
					},
					ProductTypeId = 26704,
					ProductType = 1,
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
				session = CreateNextSession(session.SessionId, endpointSetting),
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
				session = CreateNextSession(session.SessionId, endpointSetting),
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

			//var jsonData = JsonConvert.SerializeObject(getMenuResponse.Value);
			//System.IO.File.WriteAllText(@"C:\Users\Stefan\Desktop\MenuGeneration\OHEICS_RAW.txt", jsonData);

			return getMenuResponse;
		}

		private async Task<Result<string>> GetMenuId(Session session, string storeId)
		{
			var endpointSetting = Endpoints.GetMenuAndStartOrder;

			var request = new GetMenuAndStartOrderRequest
			{
				session = CreateNextSession(session.SessionId, endpointSetting),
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

			return await SendRequest<GetMenuAndStartOrderRequest, GetMenuIdResponse, string>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);
		}

		private async Task<Result<MenuRootCategory>> GetCategoryAndStartOrder(Contracts.Order order, Session session)
		{
			var endpointSetting = Endpoints.GetCategoryAndStartOrder;
			var request = new GetCategoryAndStartOrderRequest();
			try
			{
				request = new GetCategoryAndStartOrderRequest
				{
					session = CreateNextSession(session.SessionId, endpointSetting),
					request = new GetCategoryAndStartOrderRequest.RequestBody
					{
						CurrentMenuId = 0,
						FulfillmentTimeType = 1,
						OrderClass = 2,
						OrderTime = DateTime.UtcNow,
						StoreId = int.Parse(order.StoreId),
						RemoveEmptyCategory = null
					}
				};
			}
			catch(Exception ex)
			{
				return Result.Failure<MenuRootCategory>($"Error creating GetCategoryAndStartOrderRequest:{ex.Message} storeId: {order.StoreId}");
			}

			var getCategoryResponse = await SendRequest<GetCategoryAndStartOrderRequest, GetCategoryAndStartOrderResponse, MenuRootCategory>(request, endpointSetting.UrlSuffix).ConfigureAwait(false);

			return getCategoryResponse;
		}

		private async Task<Result<Storelist[]>> StoreSearch(Session session, string orderType)
		{
			var request = new StoreSearchRequest
			{
				session = CreateNextSession(session.SessionId, Endpoints.StoreSearch),
				request = new StoreSearchRequest.Request
				{
					ClientOrderType = GetOrderType(orderType),
					OrderTime = DateTime.UtcNow,
					Address = new Address
					{
						Longitude = 0,
						Latitude = 0,
						AddressType = 5,
						PostCodeOrZip = "8001"
					}
				}
			};
			return await SendRequest<StoreSearchRequest, StoreSearchResponse, Storelist[]>(request, Endpoints.StoreSearch.UrlSuffix).ConfigureAwait(false);
		}

		private async Task<Result<Storelist[]>> StoreNameSearch(Session session)
		{
			var request = new StoreNameSearchRequest
			{
				session = CreateNextSession(session.SessionId, Endpoints.StoreNameSearch),
				request = new StoreNameSearchRequest.Request()
			};
			return await SendRequest<StoreNameSearchRequest, StoreNameSearchResponse, Storelist[]>(request, Endpoints.StoreNameSearch.UrlSuffix);
		}

		private async Task<Result<Session>> StartSession(OrderAggregator? aggregator)
		{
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
			_logger.LogDebug("Object to be sent over the wire to {endpoint}",endpoint);
			_logger.LogTrace("Sent to:{endpoint} : {object}",endpoint, JsonConvert.SerializeObject(request));


			var response = await Send(CreateHttpRequest(request, HttpMethod.Post, endpoint)).ConfigureAwait(false);

			return await response.Map(async t =>
			{
				var body = await t.Content.ReadAsStringAsync().ConfigureAwait(false);

				switch (body.Length)
				{
					case >= 4000:
						_logger.LogTrace("Response from:{endpoint} = {body}", endpoint, body[..4000]);
						break;
					default:
						_logger.LogTrace("Response from:{endpoint} = {body}", endpoint, body);
						break;
				}

				if (!t.IsSuccessStatusCode)
				{
					var error = JsonConvert.DeserializeObject<Error>(body);
					return Result.Failure<string>(error?.Message);
				}

				return body;

			});
			
		}

		private async Task<Result<TResponseType>> SendRequest<TResponseType, T>(HttpRequestMessage request)
			where TResponseType : ResponseBase<T>
			where T : class
		{
			var response = await Send(request);

			return await response.Map(async t =>
			{
				var body = await t.Content.ReadAsStringAsync().ConfigureAwait(false);
				_logger.LogDebug("Response:{httpResponse.StatusCode}", t.StatusCode);
				_logger.LogTrace("Response from:{request.RequestUri} = {body}", request.RequestUri.ToString(), body);

				try
				{
					var data = JsonConvert.DeserializeObject<TResponseType>(body);
					return data?.Body.IsSuccess ?? false
						? Result.Success(data)
						: Result.Failure<TResponseType>(data?.Body?.PoSResponse);
				}
				catch(JsonException ex)
				{
					_logger.LogTrace($"Error trying to deserialize response: {ex.Message}");
					return Result.Failure<TResponseType>(body);
				}
				catch(Exception ex)
				{
					_logger.LogTrace($"Exception placing order:{ex.Message}");
					return Result.Failure<TResponseType>(body);
				}
			});

		}

		private async Task<Result<HttpResponseMessage>> Send(HttpRequestMessage requestMessage)
		{
			HttpResponseMessage httpResponse;
			try
			{
				httpResponse = await _httpClient.SendAsync(requestMessage).ConfigureAwait(false);
			}
			catch (Exception exception)
			{
				_logger.LogError("Http request {requestUri} failed with {error}",requestMessage.RequestUri.AbsoluteUri,exception.Message);
				return Result.Failure<HttpResponseMessage>(exception.Message);
			}

			return Result.Success(httpResponse);
		}

		private async Task<Result<ResponseBodyType>> SendRequest<RequestType, ResponseType, ResponseBodyType>(RequestType request, string endpoint)
			where RequestType : class
			where ResponseType : ResponseBase<ResponseBodyType>
		{
			_logger.LogDebug("Object to be sent over the wire to {endpoint}",endpoint);
			_logger.LogTrace("Sent to:{endpoint} : {requestData}",endpoint, JsonConvert.SerializeObject(request));

			var response = await Send(CreateHttpRequest(request, HttpMethod.Post, endpoint));

			return await response.Map(async t =>
			{
				var body = await t.Content.ReadAsStringAsync().ConfigureAwait(false);

				var jsonData = JsonConvert.SerializeObject(body);
				System.IO.File.WriteAllText(@"C:\Users\Stefan\Desktop\MenuGeneration\OHEICS-RAW.txt", jsonData);

				_logger.LogDebug("Response:{statusCode}", t.StatusCode);

				switch (body.Length)
				{
					case >= 4000:
						_logger.LogTrace("Response from:{endpoint} = {body}", endpoint, body[..4000]);
						break;
					default:
						_logger.LogTrace("Response from:{endpoint} = {body}",endpoint, body);
						break;
				}

				try
				{
					var settings = new JsonSerializerSettings
					{
						ContractResolver = new GenericContractResolver<ResponseBodyType>()
					};
					
					var data = JsonConvert.DeserializeObject<ResponseType>(body, settings);
					
					if (!t.IsSuccessStatusCode || data?.Body.IsSuccess == false)
					{
						_logger.LogTrace(body);
						return Result.Failure<ResponseBodyType>(data?.Body.ErrorMessage ?? t.ReasonPhrase ?? "Unknown error");
					}

					return data.Body.Data;
				}
				catch (JsonException ex)
				{
					_logger.LogTrace($"Error trying to deserialize response: {ex.Message}");
					return Result.Failure<ResponseBodyType>(body);
				}
			});
		}

		private Session CreateNextSession(string sessionId, Endpoint endpoint)
		{
			var timeStamp = GetDateTimeToken;
			return new Session()
			{
				ApplicationId = _applicationId,
				CultureCode = OheicsCultureCode,
				SessionId = sessionId,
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

		private void SetOHEICSAggregator(OrderAggregator? aggregator)
		{
			switch (aggregator)
			{
				case OrderAggregator.Bolt:
					_applicationId = _settings.OheicsSettings.BoltApplicationId;
					_accessKey = _settings.OheicsSettings.BoltAccessKey;
					break;
				case OrderAggregator.MrD:
					_applicationId = _settings.OheicsSettings.MrDApplicationId;
					_accessKey = _settings.OheicsSettings.MrDAccessKey;
					break;
				case OrderAggregator.UberEats:
					_applicationId = _settings.OheicsSettings.UberApplicationId;
					_accessKey = _settings.OheicsSettings.UberAccessKey;
					break;
				case OrderAggregator.Kiosk:
					_applicationId = _settings.OheicsSettings.KioskApplicationId;
					_accessKey = _settings.OheicsSettings.KioskAccessKey;
					break;
				default:
					break;
			}
		}

		private int GetOrderType(string orderType)
		{
			return orderType switch
			{
				nameof(OrderType.Delivery) => (int)ClientOrderTypeId.Delivery,
				nameof(OrderType.Collection) => (int)ClientOrderTypeId.Collection,
				_ => throw new NotImplementedException($"Unsupported order type: {orderType}")
			};
		}
	}
}
