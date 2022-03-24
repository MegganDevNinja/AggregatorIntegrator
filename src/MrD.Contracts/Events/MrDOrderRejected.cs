using NServiceBus;

namespace MrD.Contracts.Events
{
    public class MrDOrderRejected : IEvent
    {
        public string OrderId { get; set; } = default!;
	}
}
