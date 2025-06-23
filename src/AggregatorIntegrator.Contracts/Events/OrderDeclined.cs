using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
	public class OrderDeclined : IEvent
	{
		public string OrderId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
		public string StoreId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public string ErrorMessage { get; set; } = default!;
	}
}
