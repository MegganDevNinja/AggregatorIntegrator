using Azure.Security.KeyVault.Secrets;

namespace Automation.Services
{
	public interface ISecretClientFactory
	{
		SecretClient CreateSecretClient(string keyVaultUri);
	}
}
