using System;
using System.IO;
using System.Threading.Tasks;
using Automation.Services;
using Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using Newtonsoft.Json;

namespace Automation
{
	public class ResetOraclePassword
	{
		private readonly ILogger<ResetOraclePassword> _logger;
		private string _generatedPassword;
		private readonly Settings _settings;
		private readonly IPasswordResetService _passwordResetService;
		private readonly IBrowserAutomationService _browserService;

		public ResetOraclePassword(ILogger<ResetOraclePassword> logger, IOptions<Settings> settings, IPasswordResetService passwordResetService,
			IBrowserAutomationService browserService)
		{
			_logger = logger;
			_settings = settings.Value;
			_passwordResetService = passwordResetService;
			_browserService = browserService;
			_generatedPassword = string.Empty;
		}

		[Function("ResetOraclePassword")]
		public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "post", "get", Route = null)] HttpRequest req)
		{
			//if (await _passwordResetService.ShouldResetPasswordAsync())
			//{
			//	_logger.LogInformation("Password is due for reset. Password reset process starting...");
			//}
			//else
			//{
			//	return new StatusCodeResult(StatusCodes.Status200OK);
			//}

			try
			{
				var browserContext = await _browserService.SendResetPasswordEmailAsync(_settings.TSApiSettings.ResetPasswordUrl);
				//var page = browserContext.Pages.Count > 0 
				//	? browserContext.Pages[0] 
				//	: await _browserService.OpenNewBrowserPage(browserContext);
				////var page = await _browserService.OpenNewBrowserPage(browserContext);
				//await _browserService.NavigateToUrl(page, _settings.TSApiSettings.ResetPasswordUrl);
				//bool trySendResetPasswordEmail = await _browserService.TryFillPageFieldsAsync(page, p => _browserService.TrySendResetPasswordEmail(page));

				if (browserContext)
				{
					await _passwordResetService.TriggerLogicAppAsync();
				}
				else
				{
					_logger.LogError("Maximum retries reached. Page failed to load properly and could not fill user and org name fields.");
					return new StatusCodeResult(StatusCodes.Status504GatewayTimeout);
				}
			}
			catch (Exception ex)
			{
				_logger.LogError($"Password reset email could not be sent: {ex.Message}");
				return new StatusCodeResult(StatusCodes.Status500InternalServerError);
			}

			return new StatusCodeResult(StatusCodes.Status200OK);
		}

		[Function("CompleteOraclePasswordReset")]
		public async Task<IActionResult> PasswordResetComplete([HttpTrigger(AuthorizationLevel.Function, "post", "get", Route = null)] HttpRequest req)
		{
			string errorMessage;
			try
			{
				//var browserContext = await _browserService.GetOrCreateBrowserContextAsync();

				_logger.LogInformation("Reading request body...");
				string resetPasswordUrl = await new StreamReader(req.Body).ReadToEndAsync();
				_logger.LogInformation($"Reset password url received from request body: {resetPasswordUrl}");

				if (string.IsNullOrEmpty(resetPasswordUrl))
				{
					_logger.LogError("Request body is empty. Aborting operation.");
					return new BadRequestObjectResult(new { error = "Request body is empty." });
				}

				//var browserContext = await _browserService.SendResetPasswordEmailAsync(resetPasswordUrl);

				//var page = await _browserService.OpenNewBrowserPage();
				//await _browserService.NavigateToUrl(page, resetPasswordUrl);

				_logger.LogInformation("Generating password...");
				var generatedPassword = _passwordResetService.GeneratePassword();
				_logger.LogInformation($"Password successfully generated: {generatedPassword}");

				bool tryFillPasswordFields = await _browserService.TryFillPageFieldsAsync(resetPasswordUrl, generatedPassword);

				//if (tryFillPasswordFields)
				//{
				//	var savePassword = await _browserService.ClickSavePassword(page);
				//	if (savePassword)
				//	{
				//		return await _passwordResetService.SavePasswordToKeyVaultAsync(generatedPassword);
				//	}
				//	else
				//	{
				//		_logger.LogError("Error saving password on Oracle platform");
				//		return new StatusCodeResult(StatusCodes.Status500InternalServerError);
				//	}
				//}
				//else
				//{
				//	errorMessage = "Maximum retries reached. Page failed to load properly and could not fill password fields.";
				//	_logger.LogError(errorMessage);

				//	var notificationSent = await _passwordResetService.TriggerFailedNotificationEmailLogicApp(errorMessage);

				//	if (notificationSent is not OkObjectResult)
				//	{
				//		_logger.LogError($"Error occurred in logic app: {JsonConvert.SerializeObject(notificationSent)}");
				//	}

					return new StatusCodeResult(StatusCodes.Status504GatewayTimeout);
				//}
			}
			catch (Exception ex)
			{
				errorMessage = $"An error occurred in completing the password reset: {ex.Message}";
				_logger.LogError(errorMessage);

				var notificationSent = await _passwordResetService.TriggerFailedNotificationEmailLogicApp(errorMessage);

				if (notificationSent is not OkObjectResult)
				{
					_logger.LogError($"Error occurred in logic app: {JsonConvert.SerializeObject(notificationSent)}");
				}

				return new StatusCodeResult(StatusCodes.Status500InternalServerError);
			}
			finally
			{
				_logger.LogInformation("Password reset process complete...Tearing down browser instance.");
				await _browserService.Teardown();
			}
		}
	}
}
