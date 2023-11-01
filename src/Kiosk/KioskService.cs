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

			return await SendRequest<string>(request, $"{Urls.Webhook}", HttpMethod.Post);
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

			return await SendRequest<string>(request, $"{Urls.Webhook}", HttpMethod.Post);
		}

		private async Task<Result<T>> SendRequest<T>(object request, string endpoint, HttpMethod method)
		{
			var req = new HttpRequestMessage(method, $"{endpoint}")
			{
				Content = new StringContent(JsonConvert.SerializeObject(request))
			};

			var httpResponse = await _httpClient.SendAsync(req).ConfigureAwait(false);

			_logger.LogTrace("Kiosk Notification Response: {httpResponse}", httpResponse);

			if (!httpResponse.IsSuccessStatusCode)
			{
				_logger.LogTrace("Error trying to reach Kiosk: {httpResponse}", httpResponse);

				var errorBody = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

				//var errorResponse = JsonConvert.DeserializeObject<MenuResponse>(errorBody);

				//if (errorResponse is null)
				//	return Result.Failure<T>(httpResponse.StatusCode.ToString());

				return Result.Failure<T>("Error");
			}

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			var response = JsonConvert.DeserializeObject<T>(body);

			return Result.Success<T>(response);
		}

	}
}
