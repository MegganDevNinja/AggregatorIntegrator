using NServiceBus;

namespace Bolt.Contracts.Events
{
	public class BoltOrderDeclined : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
