using NServiceBus;

namespace MrD.Contracts.Events
{
	public class OrderDeclined : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
