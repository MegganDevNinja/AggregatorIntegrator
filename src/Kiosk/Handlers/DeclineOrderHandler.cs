using CSharpFunctionalExtensions;
using Kiosk.Contracts.Commands;
using Kiosk.Contracts.Events;
using Kiosk.Exceptions;
using Microsoft.Extensions.Logging;
using NServiceBus;
using Persistence;

namespace Kiosk.Handlers
{
	public class DeclineOrderHandler : IHandleMessages<DeclineOrder>
	{
		private readonly KioskService _kioskService;
		private readonly ILogger<DeclineOrderHandler> _logger;

		public DeclineOrderHandler(KioskService kioskService, ILogger<DeclineOrderHandler> logger)
		{
			_kioskService = kioskService;
			_logger = logger;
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
						_logger.LogTrace($"Error trying to reach Kiosk on OrderDeclined Error: {s}, Retry Count {retryCount} Forcing Retry");
						if (retryCount < 2)
							throw new ForceRetryException();

						_logger.LogTrace($"Error trying to reach Kiosk on OrderDeclined After MaxRewtry Attempts : {retryCount} Error: {s}. Continue with Order Declined Failed Flow");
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
