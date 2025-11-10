namespace UberEats.Auth
{
    internal class TokenRequest
    {
        public string client_secret { get; set; } = default!;
		public string client_id { get; set; }
        public string grant_type { get; set; } = default!;
		public string scope { get; set; } = default!;
	}
}
