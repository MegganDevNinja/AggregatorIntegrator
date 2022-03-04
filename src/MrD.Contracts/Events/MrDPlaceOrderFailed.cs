using NServiceBus;

namespace MrD.Contracts.Events
{
    public class MrDPlaceOrderFailed : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
