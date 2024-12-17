using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using NServiceBus;
using Persistence;
using Tracing.Contracts;

namespace Tracing
{
	internal class OrderUpdateHandler : IHandleMessages<OrderStatusChanged>
	{
		private readonly Repository _repository;

		public OrderUpdateHandler(Repository repository)
		{
			_repository = repository;
		}

		private async Task UpdateOrderStatus(string orderId, OrderStatus status)
		{
			var order = await _repository.Get(orderId).ConfigureAwait(false);
			order.Status = status.ToString();
			await _repository.Update(order).ConfigureAwait(false);	
		}

		public async Task Handle(OrderStatusChanged message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, message.OrderStatus);
		}
	}
}
