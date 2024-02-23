using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using NServiceBus;
using UberEats.Contracts.Events;

namespace OrderRouting
{
	public class OheicsProcess : IOrderProcessService
	{
		private readonly IMessageSession _messageSession;

		public OheicsProcess(IMessageSession messageSession)
		{
			_messageSession = messageSession;
		}
		public async Task ProcessOrder(Order order, Uri notificationEndpoint)
		{
			await _messageSession.Send(new PlaceOrder()
			{
				OrderId = order.Id,
				StoreId = order.StoreId,	
				Aggregator = OrderAggregator.MrD,
				NotificationEndpoint = notificationEndpoint
			});
		}

		public async Task ProcessOrder(string messageId, string storeId, string displayId, IMessageHandlerContext context)
		{
			await context.Publish(new UberOrderRetrieved
			{
				OrderId = messageId,
				StoreId = storeId,
				DisplayId = displayId
			});
		}
	}
}
