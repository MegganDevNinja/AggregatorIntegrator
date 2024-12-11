using AggregatorIntegrator.Contracts.Events;
using CSharpFunctionalExtensions;
using Kiosk.Contracts.Commands;
using Kiosk.Exceptions;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace Kiosk.Handlers
{
	public class ConfirmOrderHandler : IHandleMessages<ConfirmOrder>
	{
		private readonly KioskService _kioskService;
		private readonly ILogger<ConfirmOrderHandler> _logger;

		public ConfirmOrderHandler(KioskService kioskService, ILogger<ConfirmOrderHandler> logger)
		{
			_kioskService = kioskService;
			_logger = logger;
		}

		public async Task Handle(ConfirmOrder message, IMessageHandlerContext context)
		{
			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;

			await _kioskService.OrderPlaced(message.OrderId, message.Reference)
				.Match(
					() => context.Publish(new OrderConfirmed()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId

					}),
					async error =>
					{
						_logger.LogTrace($"Error trying to reach Kiosk on OrderConfirmation Error: {error}, Retry Count {retryCount} Forcing Retry");
						if (retryCount < 2)
							throw new ForceRetryException();


						_logger.LogTrace($"Error trying to reach Kiosk on OrderConfirmation After MaxRewtry Attempts : {retryCount} Error: {error}. Continue with Order Confirmation Failed Flow");
						await context.Publish(new OrderConfirmedFailed()
						{
							OrderId = message.OrderId,
							StoreId = message.StoreId,
							Aggregator = AggregatorIntegrator.Contracts.OrderAggregator.Kiosk,
							Error = error
						});
					}
				).ConfigureAwait(false);
		}
	}
}
