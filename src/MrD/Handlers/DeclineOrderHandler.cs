using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
using NServiceBus;

namespace MrD.Handlers
{
	public class DeclineOrderHandler : IHandleMessages<DeclineOrder>
	{
		private readonly MrDService _mrDService;

		public DeclineOrderHandler(MrDService mrDService)
		{
			_mrDService = mrDService;
		}

		public async Task Handle(DeclineOrder message, IMessageHandlerContext context)
		{
			await _mrDService.OrderFailed(message.NotificationEndpoint)
				.Match(
					async () => await context.Publish(new MrDOrderDeclined()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId
					}),
					async s => await context.Publish(new MrDOrderDeclinedFailed()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId,
						Error = s
					})
				).ConfigureAwait(false);
		}
	}
}

