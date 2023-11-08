using CSharpFunctionalExtensions;
using Kiosk.Contracts.Commands;
using Kiosk.Contracts.Events;
using Kiosk.Exceptions;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace Kiosk.Handlers
{
	public class ConfirmOrderHandler : IHandleMessages<ConfirmOrder>
	{
		private readonly KioskService _kioskService;

		public ConfirmOrderHandler(KioskService kioskService)
		{
			_kioskService = kioskService;
		}

		public async Task Handle(ConfirmOrder message, IMessageHandlerContext context)
		{
			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;

			await _kioskService.OrderPlaced(message.OrderId, message.Reference)
				.Match(
					() => context.Publish(new KioskOrderConfirmed()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId

					}),
					async error =>
					{
						if (retryCount < 2)
							throw new ForceRetryException();

						await context.Publish(new KioskOrderConfirmedFailed()
						{
							OrderId = message.OrderId,
							Error = error
						});
					}
				).ConfigureAwait(false);
		}
	}
}
