using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
using NServiceBus;

namespace MrD.Handlers
{
	public class ConfirmOrderHandler : IHandleMessages<ConfirmOrder>
	{
		private readonly MrDService _mrDService;

		public ConfirmOrderHandler(MrDService mrDService)
		{
			_mrDService = mrDService;
		}

		public async Task Handle(ConfirmOrder message, IMessageHandlerContext context)
		{
			await _mrDService.OrderPlaced(message.NotificationEndpoint)
				.Match(
					() => context.Publish(new MrDOrderConfirmed()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId

					}),
					s => context.Publish(new MrDOrderConfirmedFailed()
					{
						OrderId = message.OrderId,
						Error = s
					})
				).ConfigureAwait(false);
		}

	}
}
