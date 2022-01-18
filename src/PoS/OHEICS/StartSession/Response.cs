using System.Text.Json.Serialization;

namespace OHEICS.StartSession
{
    internal class Response
    {
        [JsonPropertyName("D")]
        internal ResponseBody Body { get; set; }

        internal class ResponseBody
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
