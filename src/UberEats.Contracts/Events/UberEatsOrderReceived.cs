using NServiceBus;

namespace UberEats.Contracts.Events
{
    public class UberEatsOrderReceived : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
