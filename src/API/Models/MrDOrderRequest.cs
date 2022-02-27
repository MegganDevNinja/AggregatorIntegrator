using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace API.Models
{
    public class MrDOrderRequest
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = default!;

		[JsonPropertyName("type")]
        public string Type { get; set; } = default!;

		[JsonPropertyName("notes")]
        public string Notes { get; set; } = default!;

		[JsonPropertyName("store_id")]
        public string StoreId { get; set; } = default!;

		[JsonPropertyName("items")]
        public List<MrDItem> Items { get; set; } = default!;

		[JsonPropertyName("total")]
        public decimal Total { get; set; }

        [JsonPropertyName("notification_endpoint")]
        public Uri NotificationEndpoint { get; set; } = default!;
	}
}
