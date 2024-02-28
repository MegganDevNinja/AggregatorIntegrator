using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;

namespace PoS.Orders
{
	public class OrderData
	{
		public string SessionId { get; set; } = default!;
		public float BasketTotal { get; set; }
		public string OrderId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public int PaymentOptionsId { get; set; } 
		public OrderAggregator Aggregator { get; set; }

		public bool IsEmpty()
		{
			return string.IsNullOrEmpty(SessionId) &&
				BasketTotal == 0
				&& string.IsNullOrEmpty(OrderId)
				&& string.IsNullOrEmpty(DisplayId)
				&& PaymentOptionsId == 0;
		}
	}
}
