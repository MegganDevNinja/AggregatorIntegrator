using NServiceBus;

namespace Bolt.Contracts.Events
{
	public class BoltOrderConfirmed : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
