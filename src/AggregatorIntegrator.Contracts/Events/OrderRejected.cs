using NServiceBus;

namespace AggregatorIntegrator.Contracts.Events
{
	public class OrderRejected : IEvent
	{
		public string OrderId { get; set; } = default!;
	}
}
