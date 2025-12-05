using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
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

		public async Task<bool> SendResetPasswordEmailAsync(string navigationUrl)
		{
			bool emailSent;
			bool fillPassword;
			try
			{
				var (page, navigate) = await InitializePageAndNavigateAsync(navigationUrl);

				if (navigate.StatusCode == StatusCodes.Status200OK)
				{
					emailSent = await TrySendResetPasswordEmail(page);

					if (!emailSent)
					{
						emailSent = await RetryAsync(async () =>
						await TrySendResetPasswordEmail(page),
						maxRetries: 2,
						reloadOnFail: async () =>
							await NavigateToUrl(page, _settings.TSApiSettings.ResetPasswordUrl));
					}

					return emailSent;
				}
			}
			catch (PlaywrightException ex)
			{
				_logger.LogError($"Could not send reset password email: {ex.Message}");
				return false;
			}

			return true;
		}

		private async Task<(IPage page, StatusCodeResult navigate)> InitializePageAndNavigateAsync(string navigationUrl)
		{
			var browserContext = await NewContextAsync();
			var page = await OpenNewBrowserPage(browserContext);
			var navigate = await NavigateToUrl(page, navigationUrl);
			return (page, navigate);
		}


		private async Task<bool> RetryAsync(
		   Func<Task<bool>> action,
		   int maxRetries,
		   Func<Task>? reloadOnFail = null)
			{
				for (var attempt = 0; attempt < maxRetries; attempt++)
				{
					if (await action()) return true;

					_logger.LogWarning($"Retry #{attempt + 1}");

					if (reloadOnFail is not null)
						await reloadOnFail();
				}

				return false;
			}

		private async Task<IBrowserContext> NewContextAsync()
		{
			var browser = await GetOrCreateBrowserAsync();
			return await browser.NewContextAsync();
		}

		private async Task<IBrowser> GetOrCreateBrowserAsync()
		{
			if (_browser is null || !_browser.IsConnected)
			{
				_logger.LogInformation("Launching new browser instance with Playwright...");
				_playwright = await Playwright.CreateAsync();
				_browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
				{
					Headless = false,
					Channel = "chrome",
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

		public async Task<IPage> OpenNewBrowserPage(IBrowserContext browserContext)
		{
			_logger.LogInformation("Opening a new browser page...");
			var page = await browserContext.NewPageAsync();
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

		public async Task<bool> TryFillPasswordFieldsAsync(IPage page, string newPassword)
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
				await newPasswordField.FillAsync(newPassword);
				await page.GetByLabel("Confirm Password").FillAsync(newPassword);
				_logger.LogInformation("Password fields successfully filled in...");
			}

			return passwordFieldsFilled;
		}

		public async Task<bool> TryFillPageFieldsAsync(string resetPasswordUrl, string newPassword)
		{
			int maxRetries = 2;
			int retryCount = 0;
			bool fieldsFilled = false;
			var (page, navigate) = await InitializePageAndNavigateAsync(resetPasswordUrl);

			if (navigate.StatusCode == StatusCodes.Status200OK)
			{
				while (retryCount < maxRetries && !fieldsFilled)
				{
					try
					{
						if (await TryFillPasswordFieldsAsync(page, newPassword))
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
				await _browser.DisposeAsync();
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
