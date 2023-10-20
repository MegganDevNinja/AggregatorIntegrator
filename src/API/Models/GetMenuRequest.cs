using System.Text.Json.Serialization;

namespace API.Models
{
	public class GetMenuRequest
	{
		[JsonPropertyName("aggregator")]
		public int Aggregator { get; set; }

		[JsonPropertyName("uberStoreId")]
		public string UberStoreId { get; set; } = default!;

		[JsonPropertyName("mrDMenuId")]
		public string MrDMenuId { get; set; } = default!;
	}
}
