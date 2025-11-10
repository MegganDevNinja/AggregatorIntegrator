using System;
using AggregatorIntegrator.Contracts;
using Common;

namespace API.Models
{
    public class BoltOrderRequest : BaseOrderRequest
    {
		public override string Aggregator => nameof(OrderAggregator.Bolt);
		public string provider_id { get; set; } = default!;
		public int order_id
		{
			get
			{
				return Convert.ToInt32(OrderId);
			}
			set
			{
				OrderId = value.ToString();
			}
		}
		public string order_reference_id { get; set; } = default!;
		public string order_type { get; set; } = default!;
		public string payment_type { get; set; } = default!;
		public int created_ts { get; set; }
		public string created_datetime { get; set; } = default!;
		public int due_ts { get; set; }
		public string due_datetime { get; set; } = default!;
		public BoltUserInfo customer { get; set; } = default!;
		public BoltItem[] items { get; set; } = default!;
		public BoltPrice total_order_price { get; set; } = default!;
		public string? user_note { get; set; }
	}
}
