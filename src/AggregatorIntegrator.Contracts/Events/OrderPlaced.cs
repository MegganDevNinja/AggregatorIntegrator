using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
	public class OrderPlaced : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
