using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace PoS.Contracts.Commands
{
	public class PlaceOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; }
		public string StoreId { get; set; } = default!;
		public string SessionId { get; set; } = default!;
		public float BasketTotal { get; set; }
		public int PaymentOptionsId { get; set; }
		public string OperationId { get; set; } = default!;
	}
}
