using Common;
using CSharpFunctionalExtensions;
using Kiosk.Notifications;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace Kiosk
{
	public class KioskService
	{
		private readonly HttpClient _httpClient;
		private readonly ILogger<KioskService> _logger;
		
		public KioskService(ILogger<KioskService> logger, IHttpClientFactory clientFactory)
		{
			_httpClient = clientFactory.CreateClient(Constants.KioskClient);
			_logger = logger;
		}

		public async Task<Result> OrderPlaced(string orderId, string reference)
		{
			//throw new Exception();
			return await OrderConfirmed(orderId, reference)
				.TapError(result => _logger.LogError(result))
					.Finally(result => result);
		}

		public async Task<Result> OrderFailed(string orderId, string reference)
		{
			return await OrderDeclined(orderId, reference)
				.TapError(result => _logger.LogError(result))
					.Finally(result => result);
		}

		private async Task<Result> OrderConfirmed(string orderId, string reference)
		{
			var request = new OrderConfirmedRequest
			{
				ConfirmedRequest = new[]
				{
					new ConfirmedRequest
					{
						reference = reference,
						order_number = orderId,
						status = "Confirmed"
					}
				}
			};

			return await SendRequest<string, OrderConfirmedRequest>(request, $"{Urls.Webhook}", HttpMethod.Post);
		}

		private async Task<Result> OrderDeclined(string orderId, string reference)
		{
			var request = new OrderDeclinedRequest
			{
				DeclinedRequest = new[]
				{
					new DeclinedRequest
					{
						reference = reference,
						order_number = orderId,
						status = "Declined"
					}
				}
			};

			return await SendRequest<string, OrderDeclinedRequest>(request, $"{Urls.Webhook}", HttpMethod.Post);
		}

		private async Task<Result<T>> SendRequest<T, TRequest>(TRequest request, string endpoint, HttpMethod method) where TRequest : class
		{
			HttpResponseMessage httpResponse;
			var req = new HttpRequestMessage(method, $"{endpoint}")
			{
				Content = new StringContent(JsonConvert.SerializeObject(request))
			};

			try
			{
				httpResponse = await _httpClient.SendAsync(req).ConfigureAwait(false);
				_logger.LogTrace("Kiosk Notification Response: {httpResponse}", httpResponse);
			}
			catch(Exception requestException)
			{
				_logger.LogTrace("Kiosk Notification Response Exception: {requestException}", requestException.Message);
				return Result.Failure<T>("Error");
			}

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace("Error trying to reach Kiosk: {httpResponse}", httpResponse);

				return Result.Failure<T>("Error");
			}

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			var response = JsonConvert.DeserializeObject<T>(body);

			//TODO: Stefan Check the reponse body to see if we can remove warning
			return Result.Success<T>(response);
		}

	}
}
