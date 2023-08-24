using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using NServiceBus;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

namespace UberEats.Handlers
{
	internal class DeclineOrderHandler : IHandleMessages<DeclineOrder>
	{
		private readonly UberService _uberEatsService;

		public DeclineOrderHandler(UberService uberEatsService)
		{
			_uberEatsService = uberEatsService;
		}

		public async Task Handle(DeclineOrder message, IMessageHandlerContext context)
		{
			await _uberEatsService.OrderFailed(message.OrderId)
				.Match(
				() => context.Publish(new UberOrderDeclined() { OrderId = message.OrderId, DisplayId = message.DisplayId, StoreId = message.StoreId }),
				s => context.Publish(new UberOrderDeclinedFailed() { OrderId = message.OrderId, DisplayId = message.DisplayId })
			).ConfigureAwait(false);
		}
	}
}
