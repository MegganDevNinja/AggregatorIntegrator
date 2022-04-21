using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace AggregatorIntegrator
{
    public class OrderData : ContainSagaData
    {
        public OrderAggregator Aggregator { get; set; }

        public string OrderId { get; set; } = default!;

		public string StoreId { get; set; } = default!;
    }
}
