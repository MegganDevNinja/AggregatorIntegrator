using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace UberEats.Contracts.Events
{
    public class UberOrderRetrievalFailed : IEvent
    {
        public string OrderId { get; set; } = default!;
		public string ErrorMessage { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
	}
}
