using System;
using Azure;
using Azure.Data.Tables;

namespace Persistence.Entities
{
	public class AutoScalingProperties : ITableEntity
	{
		public string PartitionKey { get; set; }
		public string RowKey { get; set; }
		public DateTimeOffset? Timestamp { get; set; }
		public ETag ETag { get; set; }
		public int? AutoScaleAtQueueLength { get; set; }
	}
}
