using Newtonsoft.Json;

namespace PoS.OHEICS.Security
{
    public class StartSessionRequest
    {
        [JsonProperty("request")]
        public RequestBody Body { get; set; } = default!;

		public class RequestBody
        {
			public object Context = null;
            public string ApplicationId { get; set; } = default!;
			public string CultureCode { get; set; } = default!;
			public string TimeStampToken { get; set; } = default!;
			public string Signature { get; set; } = default!;
        }
    }
}
