using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Events;
using NServiceBus;
using Persistence;

namespace AggregatorIntegrator.Handlers
{
	internal class OrderCompletedHandler : IHandleMessages<OrderCompleted>
	{
		private readonly Repository _repository;

		public OrderCompletedHandler(Repository repository)
		{
			_repository = repository;
		}

		public async Task Handle(OrderCompleted message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);

			await _repository.Update(order with { Status = OrderStatus.Complete });
		}
	}
}
