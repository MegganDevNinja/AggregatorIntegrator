using NServiceBus;

namespace UberEats.Contracts.Events
{
	public class UberOrderDeclinedFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
