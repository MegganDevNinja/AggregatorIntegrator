
using NServiceBus;

namespace AggregatorIntegrator.Contracts.Commands
{
	[TimeToBeReceived("00:20:00")]
	public class PlaceOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; } = default!;
	}
}
