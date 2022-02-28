using NServiceBus;

namespace Bolt.Contracts.Events
{
    public class BoltPlaceOrderFailed : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
