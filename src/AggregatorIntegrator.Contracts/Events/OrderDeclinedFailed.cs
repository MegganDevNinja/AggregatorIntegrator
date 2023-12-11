using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
	public class OrderDeclinedFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
		public string DisplayId { get; set; } = default!;
		public string Error { get; set; } = default!;
	}
}
