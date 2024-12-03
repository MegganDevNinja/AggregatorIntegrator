using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace PoS.Contracts.Commands
{
    public class PrepareOrder : ICommand
    {
        public string OrderId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public OrderPaymentOption PaymentOption { get; set; } = OrderPaymentOption.Card;
		public OrderAggregator Aggregator { get; set; }
	}
}
