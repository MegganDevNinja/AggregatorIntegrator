using System;
using Azure;
using Azure.Data.Tables;

namespace Persistence.Entities
{
	public class OheicsStore : ITableEntity
	{
		public string PartitionKey { get; set; }
		public string RowKey { get; set; }
		public string MenuType { get; set; } = default!;
		public string StoreName { get; set; } = default!;
		public string PricingGroup { get; set; } = default!;
		public bool NoShakes { get; set; }
		public bool PET { get; set; }
		public string CoffeeType { get; set; } = default!;
		public bool IsTs2Process { get; set; }
		public bool IsFullMenu { get; set; }
		public bool IsTwentyFourHour { get; set; }
		public DateTimeOffset? Timestamp { get; set; }
		public string BKId { get; set; }
		public ETag ETag { get; set; }
	}
}
