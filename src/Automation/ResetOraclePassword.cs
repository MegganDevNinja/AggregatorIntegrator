using System;
using System.Threading.Tasks;
using Automation.Services;
using Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Graph;

namespace Automation
{
	internal class ResetOraclePassword
	{
		private readonly ILogger<ResetOraclePassword> _logger;
		private readonly Settings _settings;
		private readonly IPasswordResetService _passwordResetService;

		public ResetOraclePassword(ILogger<ResetOraclePassword> logger, IOptions<Settings> settings, IPasswordResetService passwordResetService)
		{
			_logger = logger;
			_settings = settings.Value;
			_passwordResetService = passwordResetService;
		}

		[Function("ResetOraclePassword")]
		public async Task<IActionResult> StartProcessAsync([TimerTrigger("%ResetPasswordCronExpression%")] TimerInfo timer)
		{
			var shouldReset = await _passwordResetService.ShouldResetPasswordAsync();

			_logger.LogInformation("We are the winning team in the hackathon of life, no one can touch us cause we are dynamite. Whoa oh oh, whoa oh oh, whoa oh oh, whoa oh oh.");

			if (!shouldReset)
			{
				return new OkObjectResult(new
				{
					reset = shouldReset,
					message = "Password reset process did not need to be initiated"
				});
			}

			return new OkObjectResult(new
			{
				reset = shouldReset,
				message = "Password reset process successfully initiated"
			});
		}

		[Function("GenerateOraclePassword")]
		public async Task<IActionResult> GeneratePasswordAsync([HttpTrigger(AuthorizationLevel.Function, "post", "get", Route = null)] HttpRequest req)
		{
			try
			{
				_logger.LogInformation("Generating password...");

				var generatedPassword = _passwordResetService.GeneratePassword();

				_logger.LogInformation($"Password successfully generated...");
				
				var html = await _passwordResetService.BuildPasswordRevealHtml(generatedPassword);
				await _passwordResetService.SavePasswordToKeyVaultAsync(generatedPassword);

				return new ContentResult
				{
					Content = html,
					ContentType = "text/html",
					StatusCode = 200
				};
			}
			catch (Exception ex)
			{
				_logger.LogError($"An error occurred during password generation: {ex.Message}");
				return new StatusCodeResult(StatusCodes.Status500InternalServerError);
			}
		}

		[Function("ValidateOraclePassword")]
		public async Task<IActionResult> ValidatePasswordAsync([HttpTrigger(AuthorizationLevel.Function, "post", "get", Route = null)] HttpRequest req)
		{
			var isValidationSuccessful = await _passwordResetService.ValidateTSSignIn();

			if(!isValidationSuccessful)
			{
				var errorMessage = "Password reset failed due to unsuccessful sign in to Oracle Transaction Services with the new password.";
				_logger.LogError(errorMessage);

				return new OkObjectResult(new
				{
					success = false,
					message = errorMessage
				});
			}

			var successMessage = "Password reset validation successfully completed. You have signed in to Oracle with the new password.";
			_logger.LogInformation(successMessage);
			return new OkObjectResult(new
			{
				success = true,
				message = successMessage
			});
		}
	}
}
