using NServiceBus;

namespace MrD.Contracts.Events
{
	public class MrDOrderAccepted : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
