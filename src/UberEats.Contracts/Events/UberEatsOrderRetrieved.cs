using NServiceBus;

namespace UberEats.Contracts.Events
{
    public class UberEatsOrderRetrieved : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
