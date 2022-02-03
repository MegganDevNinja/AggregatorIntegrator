using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
    public class BoltOrderReceived : IEvent
    {
        public string OrderId { get; set; }
    }
}
