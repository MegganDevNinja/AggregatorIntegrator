using System.Collections.Generic;
using System.Text.Json.Serialization;
using Common;

namespace API.Models
{
	public class MrDItem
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

		public bool IsKingSizeCombo => Sku == "1007074";

		public bool IsDip => Sku.Contains("9201001")
			|| Sku.Contains("9201003")
			|| Sku.Contains("9201004")
			|| Sku.Contains("9201099")
			|| Sku.Contains("9202001")
			|| Sku.Contains("9202003")
			|| Sku.Contains("9202004");

		public bool IsNuggets => Sku.Contains("1004805");

	}
}
