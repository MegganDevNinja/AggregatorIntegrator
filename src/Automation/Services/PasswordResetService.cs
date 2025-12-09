using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Azure.Security.KeyVault.Secrets;
using Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using PasswordGenerator;

namespace Automation.Services
{
	public class PasswordResetService : IPasswordResetService
	{
		private readonly ILogger<PasswordResetService> _logger;
		private readonly SecretClient _secretClient;
		private readonly Settings _settings;
		private readonly HttpClient _httpClient;
		private readonly IFeatureManager _featureManager;
		private readonly ISecretClientFactory _secretClientFactory;
		private readonly List<string> _keyVaultUris;

		public PasswordResetService(ILogger<PasswordResetService> logger, SecretClient secretClient, IOptions<Settings> settings, HttpClient httpClient, IFeatureManager featureManager,
			ISecretClientFactory secretClientFactory) 
		{
			_logger = logger;
			_secretClient = secretClient;
			_secretClientFactory = secretClientFactory;
			_settings = settings is not null ? settings.Value : throw new ArgumentNullException(nameof(settings));
			_httpClient = httpClient;
			_featureManager = featureManager;
			_keyVaultUris = _settings.KeyVaultUris;

		}

		public async Task<bool> ShouldResetPasswordAsync()
		{
			try
			{
				if (await _featureManager.IsEnabledAsync(Constants.PasswordResetEnabled))
				{
					bool shouldReset = false;
					double daysUntilExpiration = 0;
					_ =int.TryParse(Environment.GetEnvironmentVariable("PASSWORD_VALIDITY_DAYS"), out var passwordValidityDays);

					var secret = await _secretClient.GetSecretAsync(Constants.TSPasswordName);

					if (secret.Value is not null)
					{
						_logger.LogInformation($"{Constants.TSPasswordName} successfully retrieved from Key Vault.");
						var lastUpdatedDate = secret.Value.Properties.UpdatedOn ?? secret.Value.Properties.CreatedOn;
						daysUntilExpiration = (lastUpdatedDate.Value.Date.AddDays(passwordValidityDays) - DateTime.UtcNow.Date).TotalDays;

						if (daysUntilExpiration <= 2)
						{
							_logger.LogInformation($"Password is expiring in {daysUntilExpiration}, attempting to reset...");
							shouldReset = true;
						}
						else
						{
							_logger.LogInformation($"Password still valid for {daysUntilExpiration} days. No need to reset.");
						}
					}
					else
					{
						_logger.LogError($"Failed to retrieve password from Key Vault: {secret.Value}");
					}

					return shouldReset;
				}
				else
				{
					_logger.LogInformation("Oracle Password Reset is not enabled for this environment...");
					return false;
				}
			}
			catch (Exception ex)
			{
				_logger.LogError($"Exception trying to retrieve password from Key Vault: {ex.Message}");
				return false;
			}
		}

		public async Task TriggerLogicAppAsync()
		{
			try
			{
				var response = await _httpClient.PostAsync(_settings.TSApiSettings.ResetPasswordLogicAppUrl, null);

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

		public string GeneratePassword()
		{
			_logger.LogInformation("Password generation process started...");
			var generator = new Password().IncludeLowercase().IncludeUppercase().IncludeNumeric().IncludeSpecial();
			
			return generator.Next();
		}

		public async Task<IActionResult> SavePasswordToKeyVaultAsync(string password)
		{
			try
			{
				//Save password to all environments in the keyvault i.e kiosk and aggint
				foreach(var uri in _keyVaultUris)
				{
					var secretClient = _secretClientFactory.CreateSecretClient(uri);
					var response = await secretClient.SetSecretAsync(Constants.TSPasswordName, password);

					if (response.Value is not null)
					{
						_logger.LogInformation($"Password successfully saved to Key Vault {uri} under secret name '{Constants.TSPasswordName}'.");
					}
					else
					{
						_logger.LogError($"Failed to save password to Key Vault {uri}: {response.Value}");
						return new StatusCodeResult(StatusCodes.Status400BadRequest);
					}
				}

				return new StatusCodeResult(StatusCodes.Status200OK);
			}
			catch (Exception ex)
			{
				_logger.LogError($"Exception trying to save password to Key Vault: {ex.Message}");
				return new StatusCodeResult(StatusCodes.Status500InternalServerError);
			}
		}

		public async Task<IActionResult> TriggerFailedNotificationEmailLogicApp(string errorMessage)
		{
			try
			{
				string message;
				using var content = new StringContent(errorMessage, Encoding.UTF8, "text/plain");
				var response = await _httpClient.PostAsync(_settings.TSApiSettings.FailedNotificationEmailLogicAppUrl, content);

				if (response.IsSuccessStatusCode)
				{
					message = "PasswordResetFailedNotification logic app successfully triggered...";
					_logger.LogInformation(message);
					return new OkObjectResult(message);
				}
				else
				{
					message = $"Could not trigger PasswordResetFailedNotification logic app: {response.ReasonPhrase}";
					_logger.LogError(message);
					return new BadRequestObjectResult(message);
				}
			}
			catch(Exception ex)
			{
				_logger.LogError($"Error trying to trigger PasswordResetFailedNotification logic app: {ex.Message}");
				return new StatusCodeResult(StatusCodes.Status500InternalServerError);
			}
		}
	}
}
