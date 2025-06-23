using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace UberEats.Contracts.Events
{
	public class UberOrderDeclined : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public string ErrorMessage { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; } = OrderAggregator.UberEats;
	}
}
