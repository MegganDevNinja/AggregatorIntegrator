using Common;
using CSharpFunctionalExtensions;
using Newtonsoft.Json;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MrD.Auth;
using MrD.Notification;
using Persistence;

namespace MrD
{
	public class MrDService
	{
		private readonly ILogger<MrDService> _logger;
		private readonly HttpClient _httpClient;
		private readonly Settings _settings;
		private readonly Repository _respository;

		public MrDService(ILogger<MrDService> logger, IOptions<Settings> options, IHttpClientFactory clientFactory, Repository respository)
		{
			_logger = logger;
			_httpClient = clientFactory.CreateClient(Constants.MrDClient);
			_settings = options.Value;
			_respository = respository;
		}

		public async Task<Result> OrderPlaced(string orderId) =>
			await Login()
				.Check(_ => UpdateNotification(orderId,
					new UpdateNotificationRequest { response_code = "200", response_description = "Success" }))
				.Finally(result =>
				{
					_logger.LogInformation("UpdateNotification completed");
					return result;
				});


		public async Task<Result> OrderFailed(string orderId) =>
			await Login()
				.Check(_ => UpdateNotification(orderId,
					new UpdateNotificationRequest { response_code = "500", response_description = "Failed" }))
				.Finally(result =>
				{
					_logger.LogInformation("OrderFailed completed");
					return result;
				});

		private async Task<Result> UpdateNotification(string orderId, UpdateNotificationRequest update)
		{
			var order = await _respository.Get(orderId).ConfigureAwait(false);

			return await SendRequest<UpdateNotificationResponse>(CreateHttpRequest(
				update, HttpMethod.Put, order.AggregatorEndpoint.ToString()));
		}

		private async Task<Result> GetNotification()
		{
			var loginResult = await SendRequest(null, Urls.Notification, HttpMethod.Get).ConfigureAwait(false);
			return loginResult;
		}

		private async Task<Result<Token>> Login() =>
			(await SendRequest<LoginResponse>(
				CreateHttpRequest(
					new LoginRequest()
					{
						grant_type = "password",
						user = _settings.MrDUserName,
						password = _settings.MrDPassword
					}, HttpMethod.Post, Urls.Auth)))
			.Bind(s => Result.Success(new Token(s.access_token, s.expires_in)))
			.Check(token =>
			{
				_httpClient.DefaultRequestHeaders.Authorization ??=
					new AuthenticationHeaderValue("Bearer", token.Bearer);
				return Result.Success(token);
			});

		private async Task CheckHealth()
		{
			var healthResult = await SendRequest(null, Urls.Health, HttpMethod.Get).ConfigureAwait(false);
		}

		private async Task<Result<string>> SendRequest(object request, string endpoint, HttpMethod method)
		{
			var httpResponse = await _httpClient.SendAsync(CreateHttpRequest(request, method, endpoint))
				.ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			if (!httpResponse.IsSuccessStatusCode)
			{
				return Result.Failure<string>(httpResponse.StatusCode.ToString());
			}

			return Result.Success(body);
		}

		private async Task<Result<TResponseType>> SendRequest<TResponseType>(HttpRequestMessage request)
			where TResponseType : class
		{
			var httpResponse = await _httpClient.SendAsync(request).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			if (!httpResponse.IsSuccessStatusCode)
			{
				return Result.Failure<TResponseType>(httpResponse.ReasonPhrase);
			}

			var response = JsonConvert.DeserializeObject<TResponseType>(body);

			return response != null ? Result.Success(response) : Result.Failure<TResponseType>("Serialization error");
		}

		private HttpRequestMessage CreateHttpRequest<T>(T request, HttpMethod method, string url) where T : class
		{
			var httpRequest = new HttpRequestMessage(method, url);
			var microsoftDateFormatSettings = new JsonSerializerSettings
			{
				DateFormatHandling = DateFormatHandling.MicrosoftDateFormat
			};
			var content = new StringContent(JsonConvert.SerializeObject(request, microsoftDateFormatSettings),
				Encoding.UTF8, MediaTypeNames.Application.Json);
			httpRequest.Content = content;
			_logger.LogTrace(content.ToString());
			return httpRequest;
		}
	}
}
