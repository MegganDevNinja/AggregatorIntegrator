using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Events;
using CSharpFunctionalExtensions;
using NServiceBus;
using UberEats.Contracts.Commands;

namespace UberEats.Handlers
{
	internal class AcceptOrderHandler : IHandleMessages<AcceptOrder>
	{
		private readonly UberEatsService _uberEatsService;

		public AcceptOrderHandler(UberEatsService uberEatsService)
		{
			_uberEatsService = uberEatsService;
		}

		public async Task Handle(AcceptOrder message, IMessageHandlerContext context)
		{
			await _uberEatsService.OrderPlaced(message.OrderId)
				.Match(
				() => context.Publish(new OrderConfirmed() { OrderId = message.OrderId }),
				s => context.Publish(new OrderConfirmedFailed() { OrderId = message.OrderId })
			).ConfigureAwait(false);
		}
	}
}
