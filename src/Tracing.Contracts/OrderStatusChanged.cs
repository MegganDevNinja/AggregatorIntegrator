using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace Tracing.Contracts
{
	public class OrderStatusChanged : IEvent
	{
		public string OrderId { get; set; } = default!;
		public OrderStatus OrderStatus { get; set; }

	}
}
