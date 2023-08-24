using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using NServiceBus;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

namespace UberEats.Handlers
{
	internal class ConfirmOrderHandler : IHandleMessages<ConfirmOrder>
	{
		private readonly UberService _uberEatsService;

		public ConfirmOrderHandler(UberService uberEatsService)
		{
			_uberEatsService = uberEatsService;
		}

		public async Task Handle(ConfirmOrder message, IMessageHandlerContext context)
		{
			await _uberEatsService.OrderPlaced(message.OrderId)
				.Match(
				() => context.Publish(new UberOrderConfirmed() { OrderId = message.OrderId, DisplayId = message.DisplayId, StoreId = message.StoreId}),
				s => context.Publish(new UberOrderConfirmedFailed() { OrderId = message.OrderId, DisplayId = message.DisplayId, })
			).ConfigureAwait(false);
		}
	}
}
