using NServiceBus;

namespace AggregatorIntegrator.Contracts.Commands
{
	public class AbortOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string ErrorMessage { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
	}
}
