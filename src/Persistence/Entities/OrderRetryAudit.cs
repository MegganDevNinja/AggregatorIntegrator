using System;
using Azure.Data.Tables;
using Azure;

namespace Persistence.Entities
{
	public class OrderRetryAudit : ITableEntity
	{
		public string PartitionKey { get; set; }
		public string RowKey { get; set; }
		public DateTimeOffset? Timestamp { get; set; }
		public ETag ETag { get; set; }
		public string OriginalOrder { get; set; }
		public string RetryOrder { get; set; }
	}
}
