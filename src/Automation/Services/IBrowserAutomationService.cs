using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Playwright;

namespace Automation.Services
{
	public interface IBrowserAutomationService
	{
		Task<IBrowserContext> GetOrCreateBrowserContextAsync();
		Task<IPage> OpenNewBrowserPage();
		Task<StatusCodeResult> NavigateToUrl(IPage page, string url);
		Task<bool> TrySendResetPasswordEmail(IPage page);
		Task<bool> TryFillPageFieldsAsync(IPage page, Func<IPage, Task<bool>> fillFieldsAsync);
		Task<bool> TryFillPasswordFieldsAsync(string generatedPassword, IPage page);
		Task<bool> ClickSavePassword(IPage page);
		Task Teardown();
	}
}
