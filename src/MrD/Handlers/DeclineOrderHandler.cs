using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Events;
using CSharpFunctionalExtensions;
using MrD.Contracts.Commands;
using NServiceBus;

namespace MrD.Handlers
{
	public class DeclineOrderHandler: IHandleMessages<DeclineOrder>
	{
		private readonly MrDService _mrDService;

		public DeclineOrderHandler(MrDService mrDService)
		{
			_mrDService = mrDService;
		}

		public async Task Handle(DeclineOrder message, IMessageHandlerContext context)
		{
			await _mrDService.OrderFailed(message.OrderId)
				.Match(
					() => context.Publish(new OrderDeclined() { OrderId = message.OrderId }),
					s => context.Publish(new OrderDeclinedFailed() { OrderId = message.OrderId, StoreId = message.StoreId})
				).ConfigureAwait(false);
		}
	}
}

