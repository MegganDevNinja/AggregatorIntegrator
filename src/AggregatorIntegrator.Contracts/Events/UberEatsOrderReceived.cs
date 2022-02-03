using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
    public class UberEatsOrderReceived : IEvent
    {
        public string OrderId { get; set; }
    }
}
