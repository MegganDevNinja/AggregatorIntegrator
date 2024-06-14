using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
	public class AggregatorOrderPlaced : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
		public string DisplayId { get; set; } = default!;
		public bool IsTsStore { get; set; } = default;
	}
}
