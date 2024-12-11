using System;
using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace AggregatorIntegrator
{
	public class OrderData : ContainSagaData
    {
        public OrderAggregator Aggregator { get; set; }
        public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public bool HasOrderTimedOut { get; set; }
		public bool PlacingOrder { get; set; }
		public string Reference { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public OrderPaymentOption OrderPaymentOption { get; set; } = OrderPaymentOption.Cash;
		public Uri NotificationEndpoint { get; set; } = default!;
    }
}
