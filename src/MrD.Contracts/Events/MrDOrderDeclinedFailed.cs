using NServiceBus;

namespace MrD.Contracts.Events
{
	public class MrDOrderDeclinedFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string Error { get; set; } = default!;
	}
}
