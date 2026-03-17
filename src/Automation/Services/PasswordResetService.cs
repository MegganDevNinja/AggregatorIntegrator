using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Azure.Security.KeyVault.Secrets;
using Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using PasswordGenerator;
using PoS.TransactionServices;

namespace Automation.Services
{
	public class PasswordResetService : IPasswordResetService
	{
		private readonly ILogger<PasswordResetService> _logger;
		private readonly SecretClient _secretClient;
		private readonly Settings _settings;
		private readonly HttpClient _httpClient;
		private readonly ITSAuthenticationService _tsAuthService;
		private readonly IFeatureManager _featureManager;
		private readonly ISecretClientFactory _secretClientFactory;
		private readonly List<string> _keyVaultUris;

		public PasswordResetService(ILogger<PasswordResetService> logger, SecretClient secretClient, IOptions<Settings> settings, HttpClient httpClient, ITSAuthenticationService tsAuthSservice,
			IFeatureManager featureManager, ISecretClientFactory secretClientFactory) 
		{
			_logger = logger;
			_secretClient = secretClient;
			_secretClientFactory = secretClientFactory;
			_settings = settings is not null ? settings.Value : throw new ArgumentNullException(nameof(settings));
			_httpClient = httpClient;
			_tsAuthService = tsAuthSservice;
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
							secret.Value.Properties.Enabled = false;
							await TriggerResetPasswordLogicAppAsync();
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

		public async Task TriggerResetPasswordLogicAppAsync()
		{
			try
			{
				var response = await _httpClient.PostAsync(new Uri(_settings.TSApiSettings.ResetPasswordLogicAppUrl), null);

				if (response.IsSuccessStatusCode)
				{
					_logger.LogInformation("ResetOraclePassword logic app successfully triggered...");
				}
				else
				{
					_logger.LogError($"Could not trigger ResetOraclePassword logic app: {response.ReasonPhrase}");
				}

			}
			catch (Exception ex)
			{
				_logger.LogError($"Error trying to trigger ResetOraclePassword logic app: {ex.Message}");
			}
		}

		public string GeneratePassword()
		{
			_logger.LogInformation("Password generation process started...");
			var generator = new Password().IncludeLowercase().IncludeUppercase().IncludeNumeric().IncludeSpecial();
			
			return generator.Next();
		}

		public async Task<string> BuildPasswordRevealHtml(string password)
		{
			_logger.LogInformation($"Searching {AppContext.BaseDirectory} for password reveal Html template");

			var templatePath = Path.Combine(AppContext.BaseDirectory, "HtmlTemplates", "PasswordReveal.html");
			var html = await File.ReadAllTextAsync(templatePath);
			return html.Replace("{{NEWPASSWORD}}", password, StringComparison.OrdinalIgnoreCase);
		}

		public async Task<IActionResult> SavePasswordToKeyVaultAsync(string password)
		{
			try
			{
				//Save password to keyvault in all environments i.e dev and prod
				foreach (var uri in _keyVaultUris)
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

		public async Task<bool> ValidateTSSignIn()
		{
			try
			{
				//Check that password exists
				var uri = _settings.KeyVaultUri;
				var secretClient = _secretClientFactory.CreateSecretClient(uri);
				var response = await secretClient.GetSecretAsync(Constants.TSPasswordName);

				if (response.Value is not null)
				{
					_logger.LogInformation($"{Constants.TSPasswordName} successfully retrieved from Key Vault {uri}.");
					var authorize = await _tsAuthService.Authorize();
					var signInRedirectUrl = await _tsAuthService.SignIn();

					if(authorize.IsSuccess && !string.IsNullOrEmpty(signInRedirectUrl))
					{
						_logger.LogInformation("You have signed in to Oracle. Password reset validation successfully complete.");
						return true;
					}

					return false;
				}
				else
				{
					_logger.LogError($"Failed to retrieve {Constants.TSPasswordName} from Key Vault {uri}: {response.Value}");
					return false;
				}
			}
			catch (Exception ex)
			{
				_logger.LogError($"Exception trying to sign in to Oracle: {ex.Message}");
				return false;
			}
		}
	}
}
