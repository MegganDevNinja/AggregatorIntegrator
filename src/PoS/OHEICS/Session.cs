using Newtonsoft.Json;

namespace PoS.OHEICS
{
    [JsonObject("Session")]
    public class Session
    {
        public string __type { get; set; } = default!;
		public string ApplicationId { get; set; } = default!;
		public string CultureCode { get; set; } = default!;
		public string SessionId { get; set; } = default!;
		public string TimeStampToken { get; set; } = default!;
		public string Signature { get; set; } = default!;
	}
}
