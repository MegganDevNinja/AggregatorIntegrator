using CSharpFunctionalExtensions;
using Kiosk.Contracts.Commands;
using Kiosk.Contracts.Events;
using Kiosk.Exceptions;
using NServiceBus;
using Persistence;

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
			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;

			await _kioskService.OrderFailed(message.OrderId, message.Reference)
				.Match(
					async () => await context.Publish(new KioskOrderDeclined()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId
					}),
					async s =>
					{
						if (retryCount < 2)
							throw new ForceRetryException();

						await context.Publish(new KioskOrderDeclinedFailed()
						{
							OrderId = message.OrderId,
							StoreId = message.StoreId,
							Error = s
						});
					}
				).ConfigureAwait(false);
		}
	}
}
