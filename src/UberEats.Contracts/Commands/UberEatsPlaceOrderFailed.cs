using NServiceBus;

namespace UberEats.Contracts.Commands
{
    public class UberEatsPlaceOrderFailed : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
