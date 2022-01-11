using NServiceBus;

namespace Blue.Contracts.Events
{
    public class OrderReceived : IEvent
    {
        public string OrderId { get; set; }
    }
}
