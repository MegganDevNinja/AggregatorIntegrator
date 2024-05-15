using System.Text.Json.Serialization;

namespace API.Models
{
	public class Tender
	{
		[JsonPropertyName("tenderId")]
		public int TenderId { get; set; }

		[JsonPropertyName("total")]
		public decimal Total { get; set; }
	}
}
