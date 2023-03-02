using NServiceBus;

namespace UberEats.Contracts.Events
{
    public class UberOrderRetrievalFailed : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
