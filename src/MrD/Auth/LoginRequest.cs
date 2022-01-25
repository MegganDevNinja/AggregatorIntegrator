namespace MrD.Auth
{
    internal class LoginRequest
    {
        public string grant_type { get; set; }
        public string user { get; set; }
        public string password { get; set; }
        public string identity_provider { get; set; }
        public string identity_provider_token { get; set; }
    }
}
