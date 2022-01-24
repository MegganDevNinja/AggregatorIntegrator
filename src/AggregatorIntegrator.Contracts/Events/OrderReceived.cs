using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
    public class OrderReceived : IEvent
    {
        public string OrderId { get; set; }
    }
}
