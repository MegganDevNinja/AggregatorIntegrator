
using NServiceBus;

namespace Bolt.Contracts.Events
{
	public class BoltOrderPlaced : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
