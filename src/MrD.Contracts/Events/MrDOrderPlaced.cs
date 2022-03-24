using NServiceBus;

namespace MrD.Contracts.Events
{
	public class MrDOrderPlaced : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
	}
}
