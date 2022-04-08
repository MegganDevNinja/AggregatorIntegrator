using System.Text.Json.Serialization;

namespace API.Models
{
    public class MrDItem
    {
	    [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; }

        [JsonPropertyName("sku")]
        public string Sku { get; set; } = default!;

		[JsonPropertyName("modifiers")]
		public MrDItem[]? Modifiers { get; set; } = default!;
	}
}
