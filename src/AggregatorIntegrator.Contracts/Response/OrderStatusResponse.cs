using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Contracts.Response
{
	public record OrderStatusResponse
	{
		public string OrderId { get; set; } = string.Empty;
		public string SystemStatus { get; set; } = string.Empty;
		public string OrderStatus { get; set; } = string.Empty;

		public static OrderStatusResponse Completed(string orderId, OrderStatus orderStatus)
		{
			return new OrderStatusResponse {  OrderId = orderId, SystemStatus = Contracts.SystemStatus.Complete.ToString(), OrderStatus = orderStatus.ToString()};
		}

		public static OrderStatusResponse Processing(string orderId, OrderStatus orderStatus)
		{
			return new OrderStatusResponse { OrderId = orderId, SystemStatus = Contracts.SystemStatus.Processing.ToString(), OrderStatus = orderStatus.ToString() };
		}

		public static OrderStatusResponse Failed(string orderId, OrderStatus orderStatus)
		{
			return new OrderStatusResponse { OrderId = orderId, SystemStatus = Contracts.SystemStatus.Failed.ToString(), OrderStatus = orderStatus.ToString() };
		}

	}
}
