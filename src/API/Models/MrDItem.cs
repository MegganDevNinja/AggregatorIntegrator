using System.Text.Json.Serialization;

namespace API.Models
{
    public class MrDItem
    {
	    //public MrDItem(decimal price, int quantity, string sku)
	    //{
		   // Price = price;
		   // Quantity = quantity;
		   // Sku = sku;
	    //}

	    [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; }

        [JsonPropertyName("sku")]
        public string Sku { get; set; } = default!;
	}
}
