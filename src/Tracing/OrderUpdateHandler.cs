using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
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
			await _repository.Update(order with { Status = status.ToString()}).ConfigureAwait(false);	
		}

		public async Task Handle(OrderStatusChanged message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, message.OrderStatus);
		}
	}
}
