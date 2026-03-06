using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

namespace Automation.Services
{
	public interface IPasswordResetService
	{
		Task<bool> ShouldResetPasswordAsync();
		string GeneratePassword();
		Task<string> BuildPasswordRevealHtml(string password);
		Task<IActionResult> SavePasswordToKeyVaultAsync(string password);
		Task<bool> ValidateTSSignIn();

	}
}
