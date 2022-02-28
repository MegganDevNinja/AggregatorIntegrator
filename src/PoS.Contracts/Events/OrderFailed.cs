using NServiceBus;

namespace PoS.Contracts.Events
{
    public class OrderFailed : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
