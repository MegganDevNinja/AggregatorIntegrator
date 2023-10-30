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
using MrD.Menu;
using Newtonsoft.Json;

namespace MrD
{
	public class MrDRSSPService
	{
		private readonly MenuGenerationSettings _settings;
		private readonly HttpClient _httpClient;
		private readonly HttpClient _httpGetMenuClient;
		private readonly ILogger<MrDRSSPService> _logger;

		public MrDRSSPService(ILogger<MrDRSSPService> logger ,IOptions<MenuGenerationSettings> menuSettings, IHttpClientFactory clientFactory)
		{
			_settings = menuSettings.Value;
			_httpClient = clientFactory.CreateClient(Constants.MrDRSSPClient);
			_httpGetMenuClient = clientFactory.CreateClient(Constants.MrDRSSPMenuClient);
			_logger = logger;
		}

		public async Task<Result<int>> UploadMenu(MrDMenu menu) =>
			await GetToken()
				.Finally(async _ => { 
					var menuResponse = await Upload(menu);
					return menuResponse.Map(x => x.menu_id);
				});

		public async Task<Result<MrDMenu>> GetMenu(string menuId) =>
			await SendMenuRequest<MrDMenu>(CreateHttpRequest(new GetMenuRequest(), HttpMethod.Get, $"/menus/{menuId}?flattened={false}"));

		private async Task<Result<UploadMenuResponse>> Upload(MrDMenu menu) =>
			await SendRequest<UploadMenuResponse>(CreateHttpRequest(
				menu, HttpMethod.Post, $"/menu/group/{_settings.MrD.PropertyBag["GroupId"]}"));

		private async Task<Result<Token>> GetToken() =>
			(await SendRequest<LoginResponse>(
				CreateHttpRequest(
					new LoginRequest()
					{
						grant_type = "password",
						user = _settings.MrD.Api.Id,
						password = _settings.MrD.Api.Secret
					}, HttpMethod.Post, Urls.Token)))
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
			var httpResponse = await _httpClient.SendAsync(request).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			_logger.LogDebug($"Response:{httpResponse.StatusCode}");
			_logger.LogTrace($"Response from:{request.RequestUri} = {body}");

			if (!httpResponse.IsSuccessStatusCode)
			{
				return Result.Failure<TResponseType>($"{httpResponse.ReasonPhrase} - {body}");
			}

			var response = JsonConvert.DeserializeObject<TResponseType>(body);

			return response != null ? Result.Success(response) : Result.Failure<TResponseType>("Serialization error");
		}

		private async Task<Result<TResponseType>> SendMenuRequest<TResponseType>(HttpRequestMessage request)
			where TResponseType : class
		{
			request.Headers.Add("X-API-Key", _settings.MrD.Api.XApiKey);
			request.Headers.Authorization = new AuthenticationHeaderValue("Basic", _settings.MrD.Api.AuthenticationHeader);
			
			var httpResponse = await _httpGetMenuClient.SendAsync(request).ConfigureAwait(false);

			var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

			_logger.LogDebug($"Response:{httpResponse.StatusCode}");
			_logger.LogTrace($"Response from:{request.RequestUri} = {body}");

			if (!httpResponse.IsSuccessStatusCode)
			{
				return Result.Failure<TResponseType>($"{httpResponse.ReasonPhrase} - {body}");
			}

			var response = JsonConvert.DeserializeObject<TResponseType>(body);

			return response != null ? Result.Success(response) : Result.Failure<TResponseType>("Serialization error");
		}

		private HttpRequestMessage CreateHttpRequest<T>(T request, HttpMethod method, string url) where T : class
		{
			_logger.LogDebug($"Object to be sent over the wire to {url}");
			_logger.LogTrace($"Sent to:{url} : {JsonConvert.SerializeObject(request)}");

			var httpRequest = new HttpRequestMessage(method, url);

			var content = new StringContent(JsonConvert.SerializeObject(request, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
				Encoding.UTF8, MediaTypeNames.Application.Json);
			httpRequest.Content = content;
			return httpRequest;
		}
	}
}
