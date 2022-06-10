using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Events;
using CSharpFunctionalExtensions;
using NServiceBus;
using UberEats.Contracts.Commands;

namespace UberEats.Handlers
{
	internal class DeclineOrderHandler : IHandleMessages<UberDeclineOrder>
	{
		private readonly UberEatsService _uberEatsService;

		public DeclineOrderHandler(UberEatsService uberEatsService)
		{
			_uberEatsService = uberEatsService;
		}

		public async Task Handle(UberDeclineOrder message, IMessageHandlerContext context)
		{
			await _uberEatsService.OrderFailed(message.OrderId)
				.Match(
				() => context.Publish(new OrderDeclined() { OrderId = message.OrderId }),
				s => context.Publish(new OrderDeclinedFailed() { OrderId = message.OrderId })
			).ConfigureAwait(false);
		}
	}
}
