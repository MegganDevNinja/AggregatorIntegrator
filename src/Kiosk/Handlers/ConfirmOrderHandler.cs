using CSharpFunctionalExtensions;
using Kiosk.Contracts.Commands;
using Kiosk.Contracts.Events;
using NServiceBus;
using Persistence;

namespace Kiosk.Handlers
{
	public class ConfirmOrderHandler : IHandleMessages<ConfirmOrder>
	{
		private readonly KioskService _kioskService;
		private readonly Repository _repository;

		public ConfirmOrderHandler(KioskService kioskService, Repository repository)
		{
			_kioskService = kioskService;
			_repository = repository;
		}

		public async Task Handle(ConfirmOrder message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);

			await _kioskService.OrderPlaced(message.OrderId, order.Reference)
				.Match(
					() => context.Publish(new KioskOrderConfirmed()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId

					}),
					error => context.Publish(new KioskOrderConfirmedFailed()
					{
						OrderId = message.OrderId,
						Error = error
					})
				).ConfigureAwait(false);
		}
	}
}
