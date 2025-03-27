using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Logging;
using Common;
using System.Net.Http;
using Microsoft.Extensions.Options;
using PasswordGenerator;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Automation.Services
{
	public class PasswordResetService : IPasswordResetService
	{
		private readonly ILogger<PasswordResetService> _logger;
		private readonly SecretClient _secretClient;
		private readonly Settings _settings;
		private readonly HttpClient _httpClient;

		public PasswordResetService(ILogger<PasswordResetService> logger, SecretClient secretClient, IOptions<Settings> settings, HttpClient httpClient) 
		{
			_logger = logger;
			_secretClient = secretClient;
			_settings = settings.Value;
			_httpClient = httpClient;
		}

		public async Task<bool> ShouldResetPasswordAsync()
		{
			try
			{
				bool shouldReset = false;
				double daysUntilExpiration = 0;
				int.TryParse(Environment.GetEnvironmentVariable("PASSWORD_VALIDITY_DAYS"), out var passwordValidityDays);

				var secret = await _secretClient.GetSecretAsync(Constants.TSPasswordName);

				if (secret.Value is not null)
				{

					_logger.LogInformation($"{Constants.TSPasswordName} successfully retrieved from Key Vault.");
					var lastUpdatedDate = secret.Value.Properties.UpdatedOn ?? secret.Value.Properties.CreatedOn;
					daysUntilExpiration = (lastUpdatedDate.Value.Date.AddDays(passwordValidityDays) - DateTime.UtcNow.Date).TotalDays;

					if (daysUntilExpiration >= (passwordValidityDays - 2))
					{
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
				var response = await _secretClient.SetSecretAsync(Constants.TSPasswordName, password);

				if (response.Value is not null)
				{
					_logger.LogInformation($"Password successfully saved to Key Vault under secret name '{Constants.TSPasswordName}'.");
					return new StatusCodeResult(StatusCodes.Status200OK);
				}
				else
				{
					_logger.LogError($"Failed to save password to Key Vault: {response.Value}");
					return new StatusCodeResult(StatusCodes.Status400BadRequest);
				}
			}
			catch (Exception ex)
			{
				_logger.LogError($"Exception trying to save password to Key Vault: {ex.Message}");
				return new StatusCodeResult(StatusCodes.Status500InternalServerError);
			}
		}
	}
}
