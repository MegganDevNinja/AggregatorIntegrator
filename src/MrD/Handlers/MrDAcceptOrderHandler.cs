using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
using NServiceBus;

namespace MrD.Handlers
{
	public class MrDAcceptOrderHandler : IHandleMessages<MrDAcceptOrder>
	{
		private readonly MrDService _mrDService;

		public MrDAcceptOrderHandler(MrDService mrDService)
		{
			_mrDService = mrDService;
		}
		public async Task Handle(MrDAcceptOrder message, IMessageHandlerContext context)
		{
			await _mrDService.OrderPlaced(message.OrderId,message.StoreId)
				.Match(
				() => context.Publish(new MrDOrderAccepted { OrderId = message.OrderId }),
				s => context.Publish(new MrDOrderAcceptFailed(){ OrderId = message.OrderId})
			).ConfigureAwait(false);
		}
	}
}
