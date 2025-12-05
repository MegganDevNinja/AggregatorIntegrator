using System;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Automation.Services
{
	public interface IBrowserAutomationService
	{
		Task<bool> SendResetPasswordEmailAsync(string navigationUrl);
		//Task<IPage> OpenNewBrowserPage();
		//Task<IPage> NavigateToUrl(IPage page, string url);
		Task<bool> TrySendResetPasswordEmail(IPage page);
		//p => _browserService.TryFillPasswordFieldsAsync(generatedPassword, p)
		//Task<bool> TryFillPageFieldsAsync(string resetPasswordUrl, Func<IPage, Task<bool>> fillFieldsAsync);
		Task<bool> TryFillPageFieldsAsync(string resetPasswordUrl, string newPassword);
		//Task<bool> TryFillPasswordFieldsAsync(string generatedPassword, IPage page);
		Task<bool> ClickSavePassword(IPage page);
		Task Teardown();
	}
}
