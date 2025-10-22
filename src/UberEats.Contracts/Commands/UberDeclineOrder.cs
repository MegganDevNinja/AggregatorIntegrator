
using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace UberEats.Contracts.Commands
{
	public class UberDeclineOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
		public string ErrorMessage { get; set; } = default!;
	}
}
