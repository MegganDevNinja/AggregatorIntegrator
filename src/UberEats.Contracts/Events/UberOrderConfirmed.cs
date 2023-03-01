using NServiceBus;

namespace UberEats.Contracts.Events
{
	public class UberOrderConfirmed : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
