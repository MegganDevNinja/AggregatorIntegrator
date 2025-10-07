using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Azure;
using Azure.Data.Tables;

namespace Persistence.Entities
{
	public class StoreHours : ITableEntity
	{

		public string PartitionKey { get; set; }
		public string RowKey { get; set; }
		public string BkId { get; set; }
		public string StoreName { get; set; }
		public string Monday { get; set; }
		public string Tuesday { get; set; }
		public string Wednesday { get; set; }
		public string Thursday { get; set; }
		public string Friday { get; set; }
		public string Saturday { get; set; }
		public string Sunday { get; set; }
		public DateTimeOffset? Timestamp { get; set; }
		public ETag ETag { get; set; }

		[IgnoreDataMember]
		public Dictionary<string, string> StoreHoursData 
		{
			get
			{
				return new Dictionary<string, string>
				{
					{ nameof(Monday) , Monday },
					{ nameof(Tuesday), Tuesday },
					{ nameof(Wednesday), Wednesday },
					{ nameof(Thursday), Thursday },
					{ nameof(Friday), Friday },
					{ nameof(Saturday), Saturday },
					{ nameof(Sunday), Sunday }
				};
			}
		}
	}
}
