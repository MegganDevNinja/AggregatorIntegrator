using NServiceBus;

namespace Bolt.Contracts.Events
{
    public class BoltOrderReceived : IEvent
    {
        public string OrderId { get; set; } = default!;
    }
}
