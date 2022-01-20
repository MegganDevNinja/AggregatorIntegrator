using Newtonsoft.Json;

namespace PoS.OHEICS.Security
{
    public class StartSessionRequest
    {
        [JsonProperty("request")]
        public RequestBody Body { get; set; }

        public class RequestBody
        {
            public string ApplicationId { get; set; }
            public string CultureCode { get; set; }
        }
    }
}
