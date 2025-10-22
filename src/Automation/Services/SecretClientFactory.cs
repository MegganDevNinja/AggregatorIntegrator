using System;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Logging;

namespace Automation.Services
{
	public class SecretClientFactory : ISecretClientFactory
	{
		private readonly ILogger<SecretClientFactory> _logger;
		public SecretClientFactory(ILogger<SecretClientFactory> logger)
		{
			_logger = logger;
		}

		public SecretClient CreateSecretClient(string keyVaultUri)
		{
			if (string.IsNullOrEmpty(keyVaultUri))
			{
				_logger.LogError("Key Vault Uri is null or empty, please check app configuration settings");
				return null;
			}

			return new SecretClient(new Uri(keyVaultUri), new DefaultAzureCredential());
		}
	}
}
