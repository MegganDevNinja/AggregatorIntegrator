using NServiceBus;

namespace UberEats.Contracts.Events
{
    public class UberEatsOrderNotRetrieved : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
