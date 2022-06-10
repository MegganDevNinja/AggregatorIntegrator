using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;

namespace PoS.Handlers
{
	internal class CreateOrderHandler : IHandleMessages<PlaceOrder>
	{
		private readonly OHEICSService _service;
		private readonly Repository _repository;

		public CreateOrderHandler(OHEICSService service, Repository repository)
		{
			_service = service;
			_repository = repository;
		}

		public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);

			await _service.CreateOrder(order)
				.Match(
				async () =>
				{
					await _repository.Update(order with { Status = OrderStatus.SentToPoS });

					await context.Publish(new OrderPlaced
					{
						OrderId = message.OrderId,
						StoreId = order.StoreId
					});
				},
				async s =>
				{
					await _repository.Update(order with { Status = OrderStatus.FailedSentToPoS });

					await context.Publish(new OrderAbandoned
					{
						OrderId = message.OrderId,
						StoreId = order.StoreId
					});
				}).ConfigureAwait(false);
		}
	}
}
