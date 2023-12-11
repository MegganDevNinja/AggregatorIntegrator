using NServiceBus;

namespace UberEats.Contracts.Events
{
	public class UberOrderConfirmedFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string Error { get; set; } = default!;
	}
}
