using NServiceBus;

namespace MrD.Contracts.Events
{
    public class MrDOrderReceived : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
