using NServiceBus;

namespace PoS.Contracts.Events
{
    public class OrderAbandoned : IEvent
    {
        public string OrderId { get; set; } = default!;
        public string StoreId { get; set; } = default!;
		public string Error { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public string OperationId { get; set; } = default!;
	}
}
