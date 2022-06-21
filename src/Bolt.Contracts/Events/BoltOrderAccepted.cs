using NServiceBus;

namespace Bolt.Contracts.Events
{
	public class BoltOrderAccepted : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
