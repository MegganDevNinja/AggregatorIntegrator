using System.Text.Json.Serialization;

namespace API.Models
{
    public class UberEatsOrderRequest
    {
        [JsonPropertyName("event_type")]
        public string EventType { get; set; }

        [JsonPropertyName("event_id")]
        public string EventId { get; set; }

        [JsonPropertyName("event_time")]
        public int EventTime { get; set; }

        [JsonPropertyName("meta")]
        public Meta Metadata { get; set; }

        [JsonPropertyName("resource_href")]
        public string ResourceHref { get; set; }

        public class Meta
        {
            [JsonPropertyName("resource_id")]
            public string ResourceId { get; set; }

            [JsonPropertyName("status")]
            public string Status { get; set; }

            [JsonPropertyName("user_id")]
            public string UserId { get; set; }
        }
    }
}
