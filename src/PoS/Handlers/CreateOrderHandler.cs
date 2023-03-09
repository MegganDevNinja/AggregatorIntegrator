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
				async (submittedOrder) =>
				{
					await context.Publish(new OrderPlaced
					{
						OrderId = message.OrderId,
						StoreId = order.StoreId,
						ConfirmationNumber = submittedOrder.Body.OrderConfirmationNumber
					});
				},
				async s =>
				{
					await context.Publish(new OrderAbandoned
					{
						OrderId = message.OrderId,
						StoreId = order.StoreId,
						Error = s
					});
				}).ConfigureAwait(false);
		}
	}
}
