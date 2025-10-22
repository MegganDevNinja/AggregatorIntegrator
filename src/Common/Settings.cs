using System.Collections.Generic;

namespace Common
{
	public class Settings
	{
		public string StorageConnectionString { get; set; } = default!;
		public string KeyVaultUri { get; set; } = default!;
		public List<string> KeyVaultUris { get; set; } = new();
		public List<string> StorageConnectionStrings { get; set; } = new();
		public string CanRefreshToken { get; set; } = default!;
		/// <summary>
		/// Usernames and passwords used authenticating request received by our API
		/// </summary>
		public Dictionary<string, string> UsernamePasswords { get; set; } = default!;

		public string QueueConnectionString { get; set; } = default!;

		public List<string> ApiKeys { get; set; } = default!;

		public OheicsSettings OheicsSettings { get; set; } = default!;

		public ApiClientSettings MrDApiSettings { get; set; } = default!;

		public ApiClientSettings UberEatsApiSettings { get; set; } = default!;

		public ApiClientSettings UberEatsLoginSettings { get; set; } = default!;

		public ApiClientSettings BoltApiSettings { get; set; } = default!;

		public ApiClientSettings KioskApiSettings { get; set; } = default!;
		public ApiClientSettings TSApiSettings { get; set; } = default!;
		public ApiClientSettings TSAuthApiSettings { get; set; } = default!;

		public QueueSettings QueueSettings { get; set; } = default!;

	}
}
