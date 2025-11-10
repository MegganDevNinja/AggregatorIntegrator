using System.Text.Json.Serialization;
using AggregatorIntegrator.Contracts;
using Common;

namespace API.Models
{
    public class UberEatsOrderRequest : BaseOrderRequest
	{
		public override string Aggregator => nameof(OrderAggregator.UberEats);

		public new string OrderId
		{
			get
			{
				return Metadata.ResourceId;
			}
			set
			{
				Metadata.ResourceId = value;
			}
		}

		[JsonPropertyName("event_type")]
        public string EventType { get; set; } = default!;

		[JsonPropertyName("event_id")]
        public string EventId { get; set; } = default!;

		[JsonPropertyName("event_time")]
        public long EventTime { get; set; }

        [JsonPropertyName("meta")]
        public Meta Metadata { get; set; } = default!;

		[JsonPropertyName("resource_href")]
        public string ResourceHref { get; set; } = default!;

		public class Meta
        {
            [JsonPropertyName("resource_id")]
            public string ResourceId { get; set; } = default!;

			[JsonPropertyName("status")]
            public string Status { get; set; } = default!;

			[JsonPropertyName("user_id")]
            public string UserId { get; set; } = default!;
		}
    }
}
