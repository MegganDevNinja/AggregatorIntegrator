using NServiceBus;

namespace PoS.Contracts.Events
{
    public class OrderAbandoned : IEvent
    {
        public string OrderId { get; set; } = default!;
        public string StoreId { get; set; } = default!;
	}
}
