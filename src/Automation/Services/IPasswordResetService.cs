using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

namespace Automation.Services
{
	public interface IPasswordResetService
	{
		Task<bool> ShouldResetPasswordAsync();
		Task TriggerLogicAppAsync();
		string GeneratePassword();
		Task<IActionResult> SavePasswordToKeyVaultAsync(string password);
		Task<IActionResult> TriggerFailedNotificationEmailLogicApp(string errorMessage);

	}
}
