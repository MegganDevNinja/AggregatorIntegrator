using System.Text.Json.Serialization;

namespace API.Models
{
    public class KioskItem
    {
	    [JsonPropertyName("price")]
        public decimal Price { get; set; }
		[JsonPropertyName("ordering_price")]
		public decimal OrderingPrice { get; set; }

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; }

        [JsonPropertyName("sku")]
        public string Sku { get; set; } = default!;

		[JsonPropertyName("modifiers")]
		public MrDItem[]? Modifiers { get; set; }
		public bool IsKingSizeCombo => Sku == "1007074"
			|| Sku == "1007068"
			|| Sku == "1007070"
			|| Sku == "1007072";
		public bool IsKingSizeCombo4 => Sku == "1007074";

	}
}
