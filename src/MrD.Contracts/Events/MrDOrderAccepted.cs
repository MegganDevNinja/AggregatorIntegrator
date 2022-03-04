using NServiceBus;

namespace MrD.Contracts.Events
{
	public class MrDOrderAcceptFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
