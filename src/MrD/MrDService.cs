using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Threading.Tasks;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MrD.Auth;
using MrD.Notification;
using Newtonsoft.Json;

namespace MrD
{
	public class MrDService
	{
		private readonly ILogger<MrDService> _logger;
		private readonly HttpClient _httpClient;
		private readonly Settings _settings;

		protected MrDService() { }

		public MrDService(ILogger<MrDService> logger, IOptions<Settings> options, IHttpClientFactory clientFactory)
		{
			_logger = logger;
			_httpClient = clientFactory.CreateClient(Constants.MrDClient);
			_settings = options.Value;
		}

		public virtual async Task<Result> OrderPlaced(Uri notificationEndPoint) =>
			await Login()
				.Check(_ => UpdateNotification(notificationEndPoint,
					new UpdateNotificationRequest { response_code = "200", response_description = "Success" }))
				.TapError(result => _logger.LogError(result))
				.Finally(result => result);


		public virtual async Task<Result> OrderFailed(Uri notificationEndPoint, string errorMessage) =>
			await Login()
				.Check(_ => UpdateNotification(notificationEndPoint,
					new UpdateNotificationRequest { response_code = "500", response_description = $"Failed: {errorMessage} " }))
				.TapError(result => _logger.LogError(result))
				.Finally(result => result);


		private async Task<Result> UpdateNotification(Uri notificationEndPoint, UpdateNotificationRequest update)
		{
			var updateNotificationResponse = await SendRequest<UpdateNotificationResponse>(CreateHttpRequest(
				update, HttpMethod.Put, notificationEndPoint.ToString()));

			if (updateNotificationResponse.IsFailure)
			{
				_logger.LogTrace("Error trying to reach Mr D: {updateNotificationResponse}", updateNotificationResponse);
				return Result.Failure($"Could not reach Mr D at this time: {updateNotificationResponse}");
			}

			return updateNotificationResponse;
		}

		private async Task<Result<Token>> Login() =>
			(await SendRequest<LoginResponse>(
				CreateHttpRequest(
					new LoginRequest()
					{
						grant_type = "password",
						user = _settings.MrDApiSettings.Id,
						password = _settings.MrDApiSettings.Secret
					}, HttpMethod.Post, Urls.Auth)))
			.Bind(s => Result.Success(new Token(s.access_token, s.expires_in)))
			.Check(token =>
			{
				_httpClient.DefaultRequestHeaders.Authorization ??=
					new AuthenticationHeaderValue("Bearer", token.Bearer);
				return Result.Success(token);
			});

		private async Task<Result<TResponseType>> SendRequest<TResponseType>(HttpRequestMessage request)
			where TResponseType : class
		{
			HttpResponseMessage httpResponse;
			TResponseType? response;
			try
			{
				httpResponse = await _httpClient.SendAsync(request).ConfigureAwait(false);

				var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

				if (!httpResponse.IsSuccessStatusCode)
				{
					return Result.Failure<TResponseType>(httpResponse.ReasonPhrase);
				}

				response = JsonConvert.DeserializeObject<TResponseType>(body);
			}
			catch (Exception requestException)
			{
				return Result.Failure<TResponseType>(requestException.Message);
			}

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
			httpRequest.Headers.UserAgent.ParseAdd("bk_order_integration");
			httpRequest.Headers.Add("X-Partner-Name", "burger_king");
			
			_logger.LogTrace($"{url}-{content}");
			return httpRequest;
		}
	}
}
