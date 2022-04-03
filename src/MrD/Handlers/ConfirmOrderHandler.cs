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
			await _mrDService.OrderPlaced(message.OrderId,message.StoreId)
				.Match(
				() => context.Publish(new OrderConfirmed() { OrderId = message.OrderId }),
				s => context.Publish(new OrderConfirmedFailed(){ OrderId = message.OrderId})
			).ConfigureAwait(false);
		}
	}
}
