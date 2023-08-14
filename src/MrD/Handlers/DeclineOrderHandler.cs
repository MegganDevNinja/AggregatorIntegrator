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
			//var serviceResult = await _mrDService.OrderFailed(message.NotificationEndpoint);
			//if (serviceResult.IsFailure)
			//{
			//	await context.Publish(new MrDOrderDeclinedFailed() { OrderId = message.OrderId, Error = serviceResult.Error });
			//	return;
			//}

			//await context.Publish(new MrDOrderDeclinedFailed() { OrderId = message.OrderId, Error = "rihan" });

			await _mrDService.OrderFailed(message.NotificationEndpoint)
				.Match(
					async () => await context.Publish(new MrDOrderDeclined()
					{
						OrderId = message.OrderId
					}),
					async s => await context.Publish(new MrDOrderDeclinedFailed()
					{
						OrderId = message.OrderId,
						Error = s
					})
				).ConfigureAwait(false);
		}
	}
}

