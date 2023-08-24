using NServiceBus;

namespace UberEats.Contracts.Events
{
    public class UberOrderReceived : IEvent
    {
        public string OrderId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
	}
}
