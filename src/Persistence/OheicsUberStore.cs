using System;
using AggregatorIntegrator.Contracts;
using Azure;
using Azure.Data.Tables;

namespace Persistence
{
	public class OheicsUberStore : ITableEntity
	{
		public string StoreId { get; set; } = default!;
		public string StoreName { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
		public string StoreType { get; set; } = default!;
		public string MenuType { get; set; } = default!;
		public string PartitionKey { get;  set; }
		public string RowKey { get;  set; }
		public DateTimeOffset? Timestamp { get; set; }
		public ETag ETag { get; set; }
	}
}
