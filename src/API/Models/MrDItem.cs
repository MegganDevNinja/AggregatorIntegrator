using System.Collections.Generic;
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
		public MrDItem[]? Modifiers { get; set; }

		private static readonly HashSet<string> _kingSizeCmbMainItems = new HashSet<string>
		{
			"1004007", 
			"1002003", 
			"1001001", 
			"1004001"
		};

		public bool IsKingSizeCmbMainItem(string sku, HashSet<string> processedSkus)
		{
			if (_kingSizeCmbMainItems.Contains(sku) && !processedSkus.Contains(sku))
			{
				processedSkus.Add(sku);
				return true;
			}
			return false;
		}


	}
}
