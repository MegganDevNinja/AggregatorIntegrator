using CSharpFunctionalExtensions;
using Kiosk.Contracts.Commands;
using Kiosk.Contracts.Events;
using Kiosk.Exceptions;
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
			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);

			await _kioskService.OrderPlaced(message.OrderId, order.Reference)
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
