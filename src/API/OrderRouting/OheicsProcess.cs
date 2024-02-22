using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using NServiceBus;

namespace API.OrderRouting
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
	}
}
