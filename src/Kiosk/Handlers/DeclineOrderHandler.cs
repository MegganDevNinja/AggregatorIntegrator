using CSharpFunctionalExtensions;
using Kiosk.Contracts.Commands;
using Kiosk.Contracts.Events;
using NServiceBus;

namespace Kiosk.Handlers
{
	public class DeclineOrderHandler : IHandleMessages<DeclineOrder>
	{
		private readonly KioskService _kioskService;

		public DeclineOrderHandler(KioskService kioskService)
		{
			_kioskService = kioskService;
		}

		public async Task Handle(DeclineOrder message, IMessageHandlerContext context)
		{
			await _kioskService.OrderFailed()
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
