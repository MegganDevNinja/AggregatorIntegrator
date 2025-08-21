using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Azure.Security.KeyVault.Secrets;
using Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;

namespace Automation.Services
{
	public class PriceUpdateService : IPriceUpdateService
	{
		private readonly ILogger<PriceUpdateService> _logger;
		private readonly Settings _settings;
		private readonly HttpClient _httpClient;

		public PriceUpdateService(ILogger<PriceUpdateService> logger, SecretClient secretClient, IOptions<Settings> settings, HttpClient httpClient, IFeatureManager featureManager,
			ISecretClientFactory secretClientFactory)
		{
			_logger = logger;
			_settings = settings.Value;
			_httpClient = httpClient;
		}


		public async Task TriggerLogicAppAsync()
		{
			try
			{
				var response = await _httpClient.PostAsync(_settings.TSApiSettings.PriceUpdateLogicAppUrl, null);

				if (response.IsSuccessStatusCode)
				{
					_logger.LogInformation("OraclePasswordReset logic app successfully triggered...");
				}
				else
				{
					_logger.LogError($"Could not trigger OraclePasswordReset logic app: {response.ReasonPhrase}");
				}

			}
			catch (Exception ex)
			{
				_logger.LogError($"Error trying to trigger OraclePasswordReset logic app: {ex.Message}");
			}
		}
	}
}
