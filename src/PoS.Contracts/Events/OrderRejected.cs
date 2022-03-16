using NServiceBus;

namespace PoS.Contracts.Events
{
    public class OrderRejected : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
