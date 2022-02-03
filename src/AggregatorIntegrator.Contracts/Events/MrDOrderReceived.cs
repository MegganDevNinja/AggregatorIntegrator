using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
    public class MrDOrderReceived : IEvent
    {
        public string OrderId { get; set; }
    }
}
