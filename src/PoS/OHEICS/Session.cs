using Newtonsoft.Json;

namespace PoS.OHEICS
{
    [JsonObject("Session")]
    public class Session
    {
        public string __type { get; set; }
        public string ApplicationId { get; set; }
        public string CultureCode { get; set; }
        public string SessionId { get; set; }
        public string TimeStampToken { get; set; }
        public string Signature { get; set; }
    }
}
