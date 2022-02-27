using NServiceBus;

namespace MrD.Contracts.Commands
{
    public class MrDPlaceOrderFailed : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
