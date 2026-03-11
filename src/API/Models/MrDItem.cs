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

		public bool IsKingSizeCombo => Sku == "1007074"
			|| Sku == "1007072"
			|| Sku == "1007068";

		public bool IsMegaKingBox => Sku == "1007165";
		public bool IsTwoForDeal =>
			Sku == "1007129"
			|| Sku == "1007130"
			|| Sku == "1007133"
			|| Sku == "1007134"
			|| Sku == "1007135"
			|| Sku == "1007136"
			|| Sku == "1007150"
			|| Sku == "1007151"
			|| Sku == "1007152"
			|| Sku == "1007153"
			|| Sku == "1007154"
			|| Sku == "1007155"
			|| Sku == "1007156"
			|| Sku == "1007157"
			|| Sku == "1007158"
			|| Sku == "1007159"
			|| Sku == "1007160"
			|| Sku == "1007161"
			|| Sku == "1007162"
			|| Sku == "1007163"
			|| Sku == "1007164"
			|| Sku == "1007164";

		public bool IsDip => Sku.Contains("9201001")
			|| Sku.Contains("9201003")
			|| Sku.Contains("9201004")
			|| Sku.Contains("9201099")
			|| Sku.Contains("9202001")
			|| Sku.Contains("9202003")
			|| Sku.Contains("9202004");

		public bool IsNuggets => Sku.Contains("1004805");
		public bool IsChickenOnTheBone => Sku == "1004502"
			|| Sku == "1004504"
			|| Sku == "1007194"
			|| Sku == "1007195"
			|| Sku == "1007197"
			|| Sku == "1007024"
			|| Sku == "1007196";

	}
}
