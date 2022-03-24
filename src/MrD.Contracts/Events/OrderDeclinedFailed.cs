using NServiceBus;

namespace MrD.Contracts.Events
{
	public class OrderDeclinedFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
	}
}
