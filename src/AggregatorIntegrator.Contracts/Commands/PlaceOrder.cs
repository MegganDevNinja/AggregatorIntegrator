
using System;
using NServiceBus;

namespace AggregatorIntegrator.Contracts.Commands
{
	[TimeToBeReceived("00:10:00")]
	public class PlaceOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public Uri NotificationEndpoint { get; set; } = default!;
		public OrderAggregator Aggregator { get; set; } = default!;
		public string Reference { get; set; } = default!;
		public bool IsTsStore { get; set; } = default!;
		public OrderPaymentOption OrderPaymentOption { get; set; } = OrderPaymentOption.Card;
		public string? TableNumber { get; set; } = default!;
	}
}
