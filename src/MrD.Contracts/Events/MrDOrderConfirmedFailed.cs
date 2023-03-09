using NServiceBus;

namespace MrD.Contracts.Events
{
	public class MrDOrderConfirmedFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string Error { get; set; } = default!;
	}
}
