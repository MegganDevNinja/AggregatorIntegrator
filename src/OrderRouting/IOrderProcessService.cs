using AggregatorIntegrator.Contracts;
using NServiceBus;

namespace OrderRouting
{
	public interface IOrderProcessService
	{
		Task ProcessOrder(Order order, Uri notificationEndpoint);
		Task ProcessOrder(string messageId, string storeId, string displayId, IMessageHandlerContext context);
	}
}
