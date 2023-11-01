using CSharpFunctionalExtensions;
using Kiosk.Contracts.Commands;
using Kiosk.Contracts.Events;
using NServiceBus;
using Persistence;

namespace Kiosk.Handlers
{
	public class DeclineOrderHandler : IHandleMessages<DeclineOrder>
	{
		private readonly KioskService _kioskService;
		private readonly Repository _repository;

		public DeclineOrderHandler(KioskService kioskService, Repository repository)
		{
			_kioskService = kioskService;
			_repository = repository;
		}

		public async Task Handle(DeclineOrder message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);
			
			await _kioskService.OrderFailed(message.OrderId, order.Reference)
				.Match(
					async () => await context.Publish(new KioskOrderDeclined()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId
					}),
					async s => await context.Publish(new KioskOrderDeclinedFailed()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId,
						Error = s
					})
				).ConfigureAwait(false);
		}
	}
}
