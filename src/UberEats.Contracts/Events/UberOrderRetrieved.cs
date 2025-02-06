using NServiceBus;

namespace UberEats.Contracts.Events
{
    public class UberOrderRetrieved : IEvent
    {
        public string OrderId { get; set; } = default!;
        public string StoreId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public bool IsTsStore { get; set; } = default;
		public string ErrorMessage { get; set; } = default!;
	}
}
