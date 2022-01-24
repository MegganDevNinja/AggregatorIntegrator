using NServiceBus;

namespace AggregatorIntegrator
{
    public class OrderData : ContainSagaData
    {
        public string OrderId { get; set; }
    }
}
