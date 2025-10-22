using System;
using Azure;
using Azure.Data.Tables;

namespace Persistence.Entities
{
	public class OheicsStore : ITableEntity
	{
		public string PartitionKey { get; set; } = string.Empty;
		public string RowKey { get; set; } = string.Empty;
		public string MenuType { get; set; } = string.Empty;
		public string StoreName { get; set; } = string.Empty;
		public string PricingGroup { get; set; } = string.Empty;
		public bool NoShakes { get; set; }
		public bool PET { get; set; }
		public string CoffeeType { get; set; } = string.Empty;
		public bool IsTs2Process { get; set; }
		public bool IsFullMenu { get; set; }
		public bool IsTwentyFourHour { get; set; }
		public DateTimeOffset? Timestamp { get; set; }
		public string BKId { get; set; } = string.Empty;
		public ETag ETag { get; set; }
	}
}
