using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
	public class OrderConfirmedFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
	}
}
