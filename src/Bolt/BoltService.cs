using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Bolt.Order;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace Bolt
{
	public class BoltService
    {
        private readonly HttpClient _httpClient;
        private readonly Settings _settings;
		private readonly ILogger<BoltService> _logger;

		public BoltService(ILogger<BoltService> logger, IHttpClientFactory clientFactory, IOptions<Settings> options)
		{
			_settings = options.Value;
			_httpClient = clientFactory.CreateClient(Constants.BoltClient);
			_httpClient.DefaultRequestHeaders.Add("x-external-integrator-id", _settings.BoltIntegratorId);
			_logger = logger;
		}

		public Task<Result> RejectOrder(string orderId, string storeId) =>
			HashPayload(new RejectOrderRequest { order_id = Convert.ToInt32(orderId), provider_id = storeId })
				.Bind(async res => await SendRequest(res, Urls.RejectOrder, HttpMethod.Post))
				.Finally(res => res);

		public Task<Result> AcceptOrder(string orderId, string storeId) =>
			HashPayload(new AcceptOrderRequest { order_id = Convert.ToInt32(orderId), provider_id = storeId })
				.Bind(async res => await SendRequest(res, Urls.AcceptOrder, HttpMethod.Post))
				.Finally(res => res);

		private Task<Result<object>> HashPayload(object request)
		{
			var secret = Encoding.ASCII.GetBytes(_settings.BoltSecretKey);
			var body = JsonConvert.SerializeObject(request);
			body = body.Replace(" ", "").Replace("\r\n", "").Replace("\t", "").Replace("\\", "");
			using var hmac = new HMACSHA256(secret);
			var hash = hmac.ComputeHash(Encoding.ASCII.GetBytes(body));
			var payload = Convert.ToBase64String(hash);
			_httpClient.DefaultRequestHeaders.Add("x-server-authorization-hmac-sha256", payload);
			_logger.LogWarning(body);
			_logger.LogWarning(payload);
			//var data = JsonConvert.SerializeObject(request);
			//var signature = Encoding.UTF8.GetBytes(data);
			////var secretKeyBytes = Convert.FromBase64String(_settings.BoltSecretKey);
			//var secretKeyBytes = Convert.ToBase64String(_settings.BoltSecretKey);

			//using var hmac = new HMACSHA256(secretKeyBytes);
			//var signatureBytes = hmac.ComputeHash(signature);
			//var payload = Convert.ToBase64String(signatureBytes);

			//_httpClient.DefaultRequestHeaders.Add("x-server-authorization-hmac-sha256", payload);

			return Task.FromResult(Result.Success(request));
		}

		private async Task<Result> SendRequest(object request, string endpoint, HttpMethod method)
		{
			var req = new HttpRequestMessage(method, $"{endpoint}")
			{
				Content = new StringContent(JsonConvert.SerializeObject(request))
			};
			var httpResponse = await _httpClient.SendAsync(req).ConfigureAwait(false);

			if (!httpResponse.IsSuccessStatusCode)
			{
				return Result.Failure(httpResponse.StatusCode.ToString());
			}

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			var response = JsonConvert.DeserializeObject(body);

			return Result.Success(response);
		}
	}
}
