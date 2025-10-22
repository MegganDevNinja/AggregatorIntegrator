
using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
	public class OrderTimedOut : IEvent
	{
		public string OrderId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
		public string StoreId { get; set; } = default!;
		public string ErrorMessage => "Order has timed out";
	}
}
