namespace MrD.Auth
{
    internal class LoginRequest
    {
        public string grant_type { get; set; } = default!;
		public string user { get; set; } = default!;
		public string password { get; set; } = default!;
		public string identity_provider { get; set; } = default!;
		public string identity_provider_token { get; set; } = default!;
	}
}
