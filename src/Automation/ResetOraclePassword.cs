using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using Microsoft.Playwright;
using PasswordGenerator;
using Newtonsoft.Json;
using System.Net.Http;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using System.IO;
using System;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Common;
using Microsoft.Extensions.Options;

namespace Automation
{
	public class ResetOraclePassword
	{
		private readonly ILogger<ResetOraclePassword> _logger;
		private IPlaywright _playwright;
		private IBrowser _browser;
		private static IBrowserContext _browserContext;
		private string generatedPassword;
		private string passwordResetLink;
		private string bkUsername;
		private string bkEnterpriseName;
		private static readonly HttpClient _httpClient = new HttpClient();
		private readonly Settings _settings = new Settings();

		public ResetOraclePassword(ILogger<ResetOraclePassword> logger, IOptions<Settings> settings)
		{
			_logger = logger;
			_settings = settings.Value;
		}

		[Function("ResetOraclePassword")]
		public async Task Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
		{
			_logger.LogInformation("Password reset process started.");

			bkUsername = _settings.TSApiSettings.Username;
			bkEnterpriseName = _settings.TSApiSettings.OrgShortName;
			passwordResetLink = "https://msaf-omra-idm.oracleindustry.com/oidc-ui/?root=forgotpass";

			if (string.IsNullOrEmpty(passwordResetLink))
			{
				_logger.LogError("Missing required information.");
				return;
			}

			string browserPath = Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH");
			_logger.LogInformation($"PLAYWRIGHT_BROWSERS_PATH is set to: {browserPath}");

			try
			{
				await GetOrCreateContextAsync();
			}
			catch (Exception ex)
			{
				_logger.LogError($"{ex.Message}");
			}

			try
			{
				await BeginPasswordReset();

				await TriggerLogicAppAsync("https://prod-18.southafricanorth.logic.azure.com:443/workflows/205f12712082445ebfbe603ce5694019/triggers/When_a_HTTP_request_is_received_1/paths/invoke?api-version=2016-10-01&sp=%2Ftriggers%2FWhen_a_HTTP_request_is_received_1%2Frun&sv=1.0&sig=YI3nDrcoJlREX79hsrWrt1bIwRfGXzb55GefgOyq7n4");
			}
			finally
			{
				//await Teardown();
			}
		}

		public async Task<IBrowser> GetOrCreateBrowserAsync()
		{
			if (_browser == null)
			{
				_logger.LogInformation("Launching new browser instance.");
				var playwright = await Playwright.CreateAsync();
				_browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
				{
					Headless = true,
					Args = new[] { "--no-sandbox", "--disable-setuid-sandbox", "--disable-dev-shm-usage", "--single-process" }
				});
			}
			return _browser;
		}

		public async Task<IBrowserContext> GetOrCreateContextAsync()
		{
			if (_browserContext == null)
			{
				var browser = await GetOrCreateBrowserAsync();
				_browserContext = await browser.NewContextAsync();
			}
			return _browserContext;
		}

		private async Task BeginPasswordReset()
		{
			_logger.LogInformation("Navigating to new page");
			var page = await _browserContext.NewPageAsync();
			await page.GotoAsync(passwordResetLink);

			await page.GetByLabel("Email or User Name").FillAsync(bkUsername);
			await page.GetByLabel("Enterprise Name").FillAsync(bkEnterpriseName);
			await page.GetByLabel("Send Email").ClickAsync();
		}

		[Function("CompleteOraclePasswordReset")]
		public async Task<IActionResult> PasswordResetComplete([HttpTrigger(AuthorizationLevel.Function, "post", Route = null)] HttpRequest req)
		{
			string browserPath = Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH");
			_logger.LogInformation($"PLAYWRIGHT_BROWSERS_PATH is set to: {browserPath}");

			try
			{
				await GetOrCreateContextAsync();

				_logger.LogInformation("Reading request body.");
				string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
				_logger.LogInformation($"Request body received: {requestBody}");

				if (string.IsNullOrEmpty(requestBody))
				{
					_logger.LogError("Request body is empty. Aborting operation.");
					return new BadRequestObjectResult(new { error = "Request body is empty." });
				}

				_logger.LogInformation("Opening a new browser page.");
				var page = await _browserContext.NewPageAsync();

				_logger.LogInformation($"Navigating to URL: {requestBody}");
				var response = await page.GotoAsync(requestBody, new PageGotoOptions
				{
					WaitUntil = WaitUntilState.NetworkIdle,
					Timeout = 120000 // 2 min
				});

				_logger.LogInformation($"Navigation status: {response?.Status}");
				_logger.LogInformation($"Navigation URL: {response?.Url}");

				_logger.LogInformation("Generating password.");
				GeneratePassword();
				_logger.LogInformation($"Generated password: {generatedPassword}");

				_logger.LogInformation("Checking for password fields.");

				int maxRetries = 2;
				int retryCount = 0;
				bool isPageLoaded = false;


				while (retryCount <= maxRetries && !isPageLoaded)
				{
					var newPasswordField = page.GetByLabel("New Password");
					await newPasswordField.WaitForAsync(new LocatorWaitForOptions
					{
						Timeout = 30000, // 30 seconds
						State = WaitForSelectorState.Visible
					});

					// Check visibility
					if (await newPasswordField.IsVisibleAsync())
					{
						isPageLoaded = true;
						_logger.LogInformation("Page loaded successfully.");
					}
					else
					{
						if (!isPageLoaded)
						{
							_logger.LogError("Page failed to load after retries.");
							return new StatusCodeResult(StatusCodes.Status504GatewayTimeout);
						}
					}

					_logger.LogInformation("Filling in password fields.");
					await page.GetByLabel("New Password").FillAsync(generatedPassword);
					await page.GetByLabel("Confirm Password").FillAsync(generatedPassword);
				}


				//while (retryCount <= maxRetries && !isPageLoaded)
				//{
				//	try
				//	{
				//		_logger.LogInformation($"Navigating to URL (attempt {retryCount + 1})...");
				//		var response = await page.GotoAsync(requestBody, new PageGotoOptions
				//		{
				//			WaitUntil = WaitUntilState.NetworkIdle,
				//			Timeout = 120000 // 2 min
				//		});

				//		_logger.LogInformation($"Navigation status: {response?.Status}");
				//		_logger.LogInformation($"Navigation URL: {response?.Url}");

				//		// Wait explicitly for the "New Password" field to appear
				//		var newPasswordField = page.GetByLabel("New Password");
				//		await newPasswordField.WaitForAsync(new LocatorWaitForOptions
				//		{
				//			Timeout = 30000, // 30 seconds
				//			State = WaitForSelectorState.Visible
				//		});

				//		// Check visibility
				//		if (await newPasswordField.IsVisibleAsync())
				//		{
				//			isPageLoaded = true;
				//			_logger.LogInformation("Page loaded successfully.");
				//		}
				//	}
				//	catch (TimeoutException ex)
				//	{
				//		_logger.LogWarning($"Attempt {retryCount + 1} timed out: {ex.Message}");

				//		if (retryCount < maxRetries)
				//		{
				//			_logger.LogInformation("Retrying page navigation...");
				//			await page.ReloadAsync(new PageReloadOptions
				//			{
				//				WaitUntil = WaitUntilState.NetworkIdle,
				//				Timeout = 60000 // additional 1 min
				//			});
				//		}
				//		else
				//		{
				//			_logger.LogError("Maximum retries reached. Page failed to load properly.");
				//			return new StatusCodeResult(StatusCodes.Status504GatewayTimeout);
				//		}
				//	}

				//retryCount++;
				//}

				//if (!isPageLoaded)
				//{
				//	_logger.LogError("Page failed to load after retries.");
				//	return new StatusCodeResult(StatusCodes.Status504GatewayTimeout);
				//}

				//_logger.LogInformation("Filling in password fields.");
				//await page.GetByLabel("New Password").FillAsync(generatedPassword);
				//await page.GetByLabel("Confirm Password").FillAsync(generatedPassword);

				_logger.LogInformation("Saving password to Key Vault.");
				//await SavePasswordToKeyVaultAsync(generatedPassword);

				_logger.LogInformation("Clicking 'Save Password' button.");
				//await page.GetByLabel("Save Password").ClickAsync();

				_logger.LogInformation("Password reset completed successfully.");
				return new OkObjectResult(new { message = "Password reset completed successfully" });
			}
			catch (Exception ex)
			{
				_logger.LogError($"An error occurred: {ex.Message}");
				_logger.LogError($"Stack Trace: {ex.StackTrace}");
				return new StatusCodeResult(StatusCodes.Status500InternalServerError);
			}
			finally
			{
				_logger.LogInformation("Tearing down browser instance.");
				if (_browser != null)
				{
					await Teardown();
				}
			}
		}

		public class PasswordResetData
		{
			public string PasswordResetLink { get; set; }
			public string GeneratedPassword { get; set; }
		}

		private void GeneratePassword()
		{
			_logger.LogInformation("Password gen process started.");
			var generator = new Password().IncludeLowercase().IncludeUppercase().IncludeNumeric().IncludeSpecial();
			generatedPassword = generator.Next();
		}

		private async Task Teardown()
		{
			await _browserContext.CloseAsync();
			_playwright.Dispose();
			_logger.LogInformation("Password reset process completed and resources cleaned up.");
		}

		public static async Task<bool> TriggerLogicAppAsync(string logicAppUrl)
		{
			try
			{
				var response = await _httpClient.PostAsync(logicAppUrl, null);

				return response.IsSuccessStatusCode;
			}
			catch
			{
				return false;
			}
		}

		private async Task SavePasswordToKeyVaultAsync(string password)
		{

			string kvUri = _settings.KeyVaultUri;
			string secretName = $"TSPassword";

			try
			{
				var client = new SecretClient(new Uri(kvUri), new DefaultAzureCredential());
				await client.SetSecretAsync(secretName, password);

				_logger.LogInformation($"Password saved to Key Vault under secret '{secretName}'.");
			}
			catch (Exception ex)
			{
				_logger.LogError($"Failed to save password to Key Vault: {ex.Message}");
				throw;
			}
		}
	}
}
