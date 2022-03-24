using NServiceBus;

namespace Bolt.Contracts.Events
{
	public class BoltOrderRejected : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
