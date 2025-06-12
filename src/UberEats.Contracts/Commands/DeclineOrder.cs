using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace UberEats.Contracts.Commands
{
	public class DeclineOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public string ErrorMessage { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; } = OrderAggregator.UberEats;
	}
}
