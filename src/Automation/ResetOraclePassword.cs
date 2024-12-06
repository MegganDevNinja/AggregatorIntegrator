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

namespace Automation
{
	public class ResetOraclePassword
	{
		private readonly ILogger<ResetOraclePassword> _logger;
		private IPlaywright _playwright;
		private IBrowser _browser;
		private string generatedPassword;
		private string passwordResetLink;
		private string bkUsername;
		private string bkEnterpriseName;
		private static readonly HttpClient _httpClient = new HttpClient();

		public ResetOraclePassword(ILogger<ResetOraclePassword> logger)
		{
			_logger = logger;
		}

		[Function("ResetOraclePassword")]
		public async Task Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
		{
			_logger.LogInformation("Password reset process started.");

			bkUsername = "mickyle@haefelesoftware.com";
			bkEnterpriseName = "Burger King SA";
			passwordResetLink = "https://msaf-omra-idm.oracleindustry.com/oidc-ui/?root=forgotpass";

			if (string.IsNullOrEmpty(passwordResetLink))
			{
				_logger.LogError("Missing required information.");
				return;
			}

			string browserPath = Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH");
			_logger.LogInformation($"PLAYWRIGHT_BROWSERS_PATH is set to: {browserPath}");

			_playwright = await Playwright.CreateAsync();
			_logger.LogInformation("Launching headless chromium.");
			try
			{
				_browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
				{
					Headless = true,
					Args = new[]
					{
						"--disable-dev-shm-usage", 
                        "--no-sandbox",          
                        "--disable-setuid-sandbox"
					}
				});
			}
			catch (Exception ex)
			{
				_logger.LogError($"{ex.Message}");
			}

			GeneratePassword();

			try
			{
				await BeginPasswordReset();

				await TriggerLogicAppAsync("https://prod-18.southafricanorth.logic.azure.com:443/workflows/205f12712082445ebfbe603ce5694019/triggers/When_a_HTTP_request_is_received_1/paths/invoke?api-version=2016-10-01&sp=%2Ftriggers%2FWhen_a_HTTP_request_is_received_1%2Frun&sv=1.0&sig=YI3nDrcoJlREX79hsrWrt1bIwRfGXzb55GefgOyq7n4");
			}
			finally
			{
				await Teardown();
			}
		}

		private async Task BeginPasswordReset()
		{
			_logger.LogInformation("Navigating to new page");
			var page = await _browser.NewPageAsync();
			await page.GotoAsync(passwordResetLink);

			await page.GetByLabel("Email or User Name").FillAsync(bkUsername);
			await page.GetByLabel("Enterprise Name").FillAsync(bkEnterpriseName);
			await page.GetByLabel("Send Email").ClickAsync();
		}
		[Function("CompleteOraclePasswordReset")]
		public async Task PasswordResetComplete([HttpTrigger(AuthorizationLevel.Function, "post", Route = null)] HttpRequest req)
		{
			string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
			var data = JsonConvert.DeserializeObject<PasswordResetData>(requestBody);

			var page = await _browser.NewPageAsync();
			await page.GotoAsync(data.PasswordResetLink);
			await page.GetByLabel("New Password").FillAsync(data.GeneratedPassword);
			await page.GetByLabel("Confirm Password").FillAsync(data.GeneratedPassword);
			await page.GetByLabel("Save Password").ClickAsync();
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
			await _browser.CloseAsync();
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
	}
}
