using Newtonsoft.Json;

namespace PoS.OHEICS.Security
{
    public class StartSessionResponse
    {
        [JsonProperty("D")]
        public ResponseBody Body { get; set; }

        public class ResponseBody
        {
            public string __type { get; set; }
            public object Context { get; set; }
            public string ErrorMessage { get; set; }
            public int ErrorType { get; set; }
            public bool IsOrderClosedinPos { get; set; }
            public bool IsSuccess { get; set; }
            public object ValidationErrors { get; set; }
            public int BrandId { get; set; }
            public int ChannelId { get; set; }
            public int ClientId { get; set; }
            public int ResultType { get; set; }
            public Session Session { get; set; }
        }
    }
}
