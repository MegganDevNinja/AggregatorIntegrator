using System;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Automation.Services
{
	internal interface IBrowserAutomationService
	{
		Task<bool> SendResetPasswordEmailAsync(string navigationUrl);
		Task<bool> TrySendResetPasswordEmail(IPage page);
		Task<bool> TryFillPageFieldsAsync(string resetPasswordUrl, string newPassword);
		Task<bool> ClickSavePassword(IPage page);
	}
}
