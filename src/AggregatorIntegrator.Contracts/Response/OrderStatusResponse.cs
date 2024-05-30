using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Contracts.Response
{
	public class OrderStatusResponse
	{
		public string orderId { get; set; }
		public SystemStatus systemStatus { get; set; }
		public OrderStatus orderStatus { get; set; }
	}
}
