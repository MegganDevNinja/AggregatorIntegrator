using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using PoS.Extensions;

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

			var res = await _service.CreateOrder(order.AsPoSOrder());

			if (res.IsFailure)
			{
				await _repository.Update(order with { Status = OrderStatus.FailedSentToPoS });

				await context.Publish(new OrderAbandoned
				{
					OrderId = message.OrderId,
					StoreId = order.StoreId
				});
				return;
			}

			await _repository.Update(order with { Status = OrderStatus.SentToPoS });

			await context.Publish(new OrderPlaced
			{
				OrderId = message.OrderId,
				StoreId = order.StoreId
			});
		}
	}
}
