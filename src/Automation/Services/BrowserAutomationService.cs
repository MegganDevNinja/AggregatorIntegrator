using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs;
using Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;

namespace Automation.Services
{
	public class BrowserAutomationService : IBrowserAutomationService
	{
		private readonly ILogger<BrowserAutomationService> _logger;
		private IBrowserContext _browserContext;
		private IBrowser _browser;
		private IPlaywright _playwright;
		private readonly Settings _settings;
		private string _generatedPassword;

		public BrowserAutomationService(ILogger<BrowserAutomationService> logger, IOptions<Settings> settings)
		{
			_logger = logger;
			_settings = settings.Value;
		}

		public async Task<IBrowserContext> GetOrCreateBrowserContextAsync()
		{
			if (_browserContext == null)
			{
				var browser = await GetOrCreateBrowserAsync();
				_browserContext = await browser.NewContextAsync();
			}
			return _browserContext;
		}

		private async Task<IBrowser> GetOrCreateBrowserAsync()
		{
			if (_browser == null)
			{
				_logger.LogInformation("Launching new browser instance with Playwright...");
				_playwright = await Playwright.CreateAsync();

				Environment.SetEnvironmentVariable("DEBUG", "pw:api");
				_browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
				{
					Headless = true,
					Args = new[]
					{
						"--no-sandbox",
						"--disable-setuid-sandbox",
						"--disable-dev-shm-usage",
						"--single-process"
					}
				});
			}
			return _browser;
		}

		public async Task<IPage> OpenNewBrowserPage()
		{
			_logger.LogInformation("Opening a new browser page...");

			var page = await _browserContext.NewPageAsync();
			_logger.LogInformation($"Page created: {page is not null}");

			return page;
		}

		public async Task<StatusCodeResult> NavigateToUrl(IPage page, string url)
		{
			_logger.LogInformation($"Navigating to URL for: {url}");
			IResponse response;
			try
			{
				response = await page.GotoAsync(url);

				if (response.Status != 200)
				{
					_logger.LogError($"Could not navigate to {url} page: {response.Status}");
				}
				else
				{
					_logger.LogInformation($"Successfully navigated to {url}...");
				}
			}
			catch (Exception ex)
			{
				_logger.LogError($"Error trying to navigate to {nameof(url)} page: {ex.Message}");
				return new StatusCodeResult(StatusCodes.Status500InternalServerError);
			}

			return new StatusCodeResult(response.Status);
		}

		public async Task<bool> TrySendResetPasswordEmail(IPage page)
		{
			await page.GetByLabel("Email or User Name").WaitForAsync(new()
			{
				State = WaitForSelectorState.Visible,
				Timeout = 10000 // 10 seconds max
			});

			bool emailOrUsernameFilled = false;
			var emailOrUsernameField = page.GetByLabel("Email or User Name");

			if (await emailOrUsernameField.IsVisibleAsync())
			{
				emailOrUsernameFilled = true;
				await emailOrUsernameField.FillAsync(_settings.TSApiSettings.Username);
				await page.GetByLabel("Enterprise Name").FillAsync(_settings.TSApiSettings.OrgShortName);
				await page.GetByLabel("Send Email").ClickAsync();
				_logger.LogInformation("Reset password email successfully sent...");
			}

			return emailOrUsernameFilled;
		}

		public async Task<bool> TryFillPasswordFieldsAsync(string generatedPassword, IPage page)
		{
			_logger.LogInformation("Checking for password fields...");
			await page.GetByLabel("New Password").WaitForAsync(new()
			{
				State = WaitForSelectorState.Visible,
				Timeout = 10000 // 10 seconds max
			});

			bool passwordFieldsFilled = false;
			var newPasswordField = page.GetByLabel("New Password");

			if (await newPasswordField.IsVisibleAsync())
			{
				passwordFieldsFilled = true;
				_logger.LogInformation("Page loaded successfully, filling in passwords...");
				await newPasswordField.FillAsync(generatedPassword);
				await page.GetByLabel("Confirm Password").FillAsync(generatedPassword);
				_logger.LogInformation("Password fields successfully filled in...");
			}

			return passwordFieldsFilled;
		}

		public async Task<bool> TryFillPageFieldsAsync(IPage page, Func<IPage, Task<bool>> TryFillFieldsAsync)
		{
			int maxRetries = 2;
			int retryCount = 0;
			bool fieldsFilled = false;

			while (retryCount < maxRetries && !fieldsFilled)
			{
				try
				{
					if (await TryFillFieldsAsync(page))
					{
						fieldsFilled = true;
					}
					else
					{
						_logger.LogInformation("Could not find relevant page fields, Reloading page...");
						await UploadScreenshotToBlobStorage(page);
						await page.ReloadAsync(new PageReloadOptions
						{
							WaitUntil = WaitUntilState.DOMContentLoaded
						});
					}
				}
				catch (Exception ex)
				{
					await UploadScreenshotToBlobStorage(page);
					_logger.LogError($"Error trying to fill page fields: {ex.Message}, check blob storage for latest screenshot.");
				}
				retryCount++;
			}

			return fieldsFilled;
		}

		public async Task<bool> ClickSavePassword(IPage page)
		{
			try
			{
				_logger.LogInformation("Clicking 'Save Password' button...");
				await page.GetByLabel("Save Password").ClickAsync();
				_logger.LogInformation("Password successfully saved on Oracle platform.");
				return true;
			}
			catch (Exception ex)
			{
				_logger.LogError($"Could not save password on Oracle platform: {ex.Message}");
				return false;
			}
		}

		private async Task UploadScreenshotToBlobStorage(IPage page)
		{
			await page.ScreenshotAsync(new PageScreenshotOptions { Path = null }).ContinueWith(async task =>
			{
				try
				{
					var screenshotBytes = await page.ScreenshotAsync(new PageScreenshotOptions { FullPage = true });

					using (var stream = new MemoryStream(screenshotBytes))
					{
						// Upload to Azure Blob Storage
						string blobName = $"passwordscreenshot - {Guid.NewGuid()}.png";
						var blobClient = new BlobClient(_settings.StorageConnectionString, Constants.LookUpBlobContainerName, blobName);
						await blobClient.UploadAsync(stream, new BlobHttpHeaders { ContentType = "image/png" });

						_logger.LogInformation($"{blobName} uploaded successfully to lookup blob storage container...");
					}
				}
				catch (Exception ex)
				{
					_logger.LogError($"Error uploading screenshot to images container: {ex.Message}");
				}
			});
		}

		public async Task Teardown()
		{
			if (_browser is not null)
			{
				await _browserContext.CloseAsync();
				_playwright.Dispose();
				_logger.LogInformation("Password reset process completed and resources cleaned up.");
			}
			else
			{
				_logger.LogInformation("Browser has been closed, no resources to clean up.");
			}
		}
	}
}
