using System;
using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace PoS.Contracts.Commands
{
    public class TSPrepareOrder : ICommand
    {
        public string OrderId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public OrderPaymentOption PaymentOption { get; set; } = OrderPaymentOption.Card;
		public OrderAggregator Aggregator { get; set; }
		public Uri NotificationEndpoint { get; set; } = default!;
		public string OperationID { get; set; } = default!;
	}
}
