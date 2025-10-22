using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure;
using Azure.Data.Tables;

namespace Persistence.Entities
{
	public class MasterStores : ITableEntity
	{
		public string PartitionKey { get; set; }
		public string RowKey { get; set; }

		public DateTimeOffset? Timestamp { get; set; }

		public Int32 RBINumber { get; set; }

		public string KioskId { get; set; }

		public string MenuType { get; set; } = default!;

		public string MrDId { get; set; }

		public string PriceGroup { get; set; } = default!;

		public string RBIId { get; set; }

		public string StoreName { get; set; } = default!;

		public string StoreType { get; set; }
		public ETag ETag { get; set; }

		public string UberId { get; set; }
	}
}
