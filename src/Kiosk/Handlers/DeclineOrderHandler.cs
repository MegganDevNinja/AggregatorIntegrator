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

		public DeclineOrderHandler(KioskService kioskService, Repository repository)
		{
			_kioskService = kioskService;
		}

		public async Task Handle(DeclineOrder message, IMessageHandlerContext context)
		{
			
			await _kioskService.OrderFailed(message.OrderId, message.Reference)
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
