using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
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
			await _mrDService.OrderFailed(message.OrderId, message.StoreId)
				.Match(
					() => context.Publish(new OrderDeclined() { OrderId = message.OrderId }),
					s => context.Publish(new OrderDeclinedFailed() { OrderId = message.OrderId, StoreId = message.StoreId})
				).ConfigureAwait(false);
		}
	}
}

