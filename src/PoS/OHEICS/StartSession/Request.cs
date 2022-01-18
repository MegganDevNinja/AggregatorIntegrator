using System.Text.Json.Serialization;

namespace OHEICS.StartSession
{
    internal class Request
    {
        [JsonPropertyName("request")]
        internal RequestBody Body { get; set; }

        internal class RequestBody
        {
            public string ApplicationId { get; set; }
            public string CultureCode { get; set; }
        }
    }
}
