using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace OrderRouting
{
	public class TS2Process : IOrderProcessService
	{
		public async Task ProcessOrder(Order order, Uri notificationEndpoint)
		{
			
		}

		public async Task ProcessOrder(string messageId, string storeId, string displayId, IMessageHandlerContext context)
		{
			
		}
	}
}
