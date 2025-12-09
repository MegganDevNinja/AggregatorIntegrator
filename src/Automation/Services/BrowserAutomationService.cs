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
	internal class BrowserAutomationService : IBrowserAutomationService
	{
		private readonly ILogger<BrowserAutomationService> _logger;
		private IBrowserContext? _browserContext;
		private IBrowser? _browser;
		private IPlaywright? _playwright;
		private readonly Settings _settings;
		private static readonly string[] _options =
		{
			"--disable-dev-shm-usage",
			"--disable-gpu",
			"--no-sandbox"
		};

		public BrowserAutomationService(ILogger<BrowserAutomationService> logger, IOptions<Settings> settings)
		{
			_logger = logger;
			_settings = settings is not null ? settings.Value : throw new ArgumentNullException(nameof(settings));
		}

		public async Task<bool> SendResetPasswordEmailAsync(string navigationUrl)
		{
			bool emailSent = false;
			int maxRetries = 2;
			int retryCount = 0;
			_browser = null;
			_browserContext = null;
			_playwright = null;

			while (retryCount < maxRetries && !emailSent)
			{
				try
				{
					var (page, navigate) = await InitializePageAndNavigateAsync(navigationUrl);

					if(navigate.StatusCode != StatusCodes.Status200OK)
					{
						_logger.LogError($"Failed to navigate to {navigationUrl}: {navigate.StatusCode}");
						retryCount++;
					}
					
					if (await TrySendResetPasswordEmail(page))
					{
						emailSent = true;
					}
					else
					{
						_logger.LogInformation("Could not find relevant page fields, Reloading page...");
						await UploadScreenshotToBlobStorageAsync(page);
						await page.ReloadAsync(new PageReloadOptions
						{
							WaitUntil = WaitUntilState.DOMContentLoaded
						});
						retryCount++;
					}

					if (page is not null && emailSent)
						await page.CloseAsync();
				}
				catch (PlaywrightException ex)
				{
					_logger.LogError($"Could not send reset password email: {ex.Message}");
					retryCount++;
				}
				finally
				{
					if (_browserContext is not null) await _browserContext.CloseAsync();
					if (_browser is not null) await _browser.CloseAsync();
					if (_playwright is not null) _playwright.Dispose();
				}

				if(!emailSent)
				{
					_logger.LogInformation($"Attempting retry {retryCount} of sending reset password email...");
					continue;
				}
			}
			
			return emailSent;
		}

		private async Task<(IPage page, StatusCodeResult navigate)> InitializePageAndNavigateAsync(string navigationUrl)
		{
			var browserContext = await NewContextAsync();
			var page = await OpenNewBrowserPageAsync(browserContext);
			var navigate = await NavigateToUrlAsync(page, navigationUrl);
			return (page, navigate);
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
					Headless = true,
					//Channel = "chrome",
					Args = _options
				});
			}
			return _browser;
		}

		public async Task<IPage> OpenNewBrowserPageAsync(IBrowserContext browserContext)
		{
			_logger.LogInformation("Opening a new browser page...");
			var page = await browserContext.NewPageAsync();
			return page;
		}

		public async Task<StatusCodeResult> NavigateToUrlAsync(IPage page, string url)
		{
			_logger.LogInformation($"Navigating to URL for: {url}");
			IResponse? response;
			try
			{
				response = await page.GotoAsync(url);

				if (response?.Status != 200)
				{
					_logger.LogError($"Could not navigate to {url} page: {response?.Status}");
				}
				else
				{
					_logger.LogInformation($"Successfully navigated to {url}...");
				}
			}
			catch (Exception ex)
			{
				_logger.LogError($"Error trying to navigate to {nameof(url)} page: {ex.Message}");
				return new StatusCodeResult(StatusCodes.Status400BadRequest);
			}

			return new StatusCodeResult(response?.Status ?? StatusCodes.Status400BadRequest);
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

				await emailOrUsernameField.FillAsync("BKSA_HAEFELE_TEST");
				await page.GetByLabel("Enterprise Name").FillAsync("BKS");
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
			_browser = null;
			_browserContext = null;
			_playwright = null;

			while (retryCount < maxRetries && !fieldsFilled)
			{
				try
				{
					var (page, navigate) = await InitializePageAndNavigateAsync(resetPasswordUrl);

					if (navigate.StatusCode != StatusCodes.Status200OK)
					{
						_logger.LogError($"Failed to navigate to {resetPasswordUrl}: {navigate.StatusCode}");
						retryCount++;
					}

					if (await TryFillPasswordFieldsAsync(page, newPassword))
					{
						fieldsFilled = true;
						await ClickSavePassword(page);
					}
					else
					{
						_logger.LogInformation("Could not find relevant page fields, Reloading page...");
						await UploadScreenshotToBlobStorageAsync(page);
						await page.ReloadAsync(new PageReloadOptions
						{
							WaitUntil = WaitUntilState.DOMContentLoaded
						});
						retryCount++;
					}

					if (page is not null && fieldsFilled)
						await page.CloseAsync();
				}
				catch (Exception ex)
				{
					_logger.LogError($"Error trying to fill page fields: {ex.Message}, check blob storage for latest screenshot.");
					retryCount++;
				}
				finally
				{
					if (_browserContext is not null) await _browserContext.CloseAsync();
					if (_browser is not null) await _browser.CloseAsync();
					if (_playwright is not null) _playwright.Dispose();
				}

				if (!fieldsFilled)
				{
					_logger.LogInformation($"Attempting retry {retryCount} of sending reset password email...");
					continue;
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

		private async Task UploadScreenshotToBlobStorageAsync(IPage page)
		{
			try
			{
				var screenshotBytes = await page.ScreenshotAsync(new PageScreenshotOptions { FullPage = true });

				await using var stream = new MemoryStream(screenshotBytes);
				
				// Upload to Azure Blob Storage
				string blobName = $"passwordscreenshot - {Guid.NewGuid()}.png";
				var blobClient = new BlobClient(_settings.StorageConnectionString, Constants.LookUpBlobContainerName, blobName);
				await blobClient.UploadAsync(stream, new BlobHttpHeaders { ContentType = "image/png" });

				_logger.LogInformation($"{blobName} uploaded successfully to lookup blob storage container...");
				
			}
			catch (Exception ex)
			{
				_logger.LogError($"Error uploading screenshot to images container: {ex.Message}");
			}
			
		}

		public async Task Teardown()
		{
			if (_browser is not null)
			{
				await _browser.DisposeAsync();
				_playwright?.Dispose();
				_logger.LogInformation("Password reset process completed and resources cleaned up.");
			}
			else
			{
				_logger.LogInformation("Browser has been closed, no resources to clean up.");
			}
		}
	}
}
