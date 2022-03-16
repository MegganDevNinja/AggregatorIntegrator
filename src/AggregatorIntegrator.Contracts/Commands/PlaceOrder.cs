
using NServiceBus;

namespace AggregatorIntegrator.Contracts.Commands
{
	public class PlaceOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; } = default!;
	}
}
