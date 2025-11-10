using NServiceBus;

namespace PoS.Contracts.Events
{
    public class OrderPlaced : IEvent
    {
        public string OrderId { get; set; } = default!;
        public string StoreId { get; set; } = default!;
		public string ConfirmationNumber { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
	}
}
