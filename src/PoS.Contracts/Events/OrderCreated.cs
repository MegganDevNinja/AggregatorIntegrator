using NServiceBus;

namespace PoS.Contracts.Events
{
    public class OrderCreated : IEvent
    {
        public string OrderId { get; set; } = default!;
        public string StoreId { get; set; } = default!;
    }
}
