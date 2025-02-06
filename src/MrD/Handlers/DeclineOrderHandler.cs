using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
using MrD.Exceptions;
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
			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;

			await _mrDService.OrderFailed(message.NotificationEndpoint, message.Error)
				.Match(
					async () => await context.Publish(new MrDOrderDeclined()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId
					}),
					async s =>
					{
						if (retryCount < 2)
							throw new ForceRetryException();

						await context.Publish(new MrDOrderDeclinedFailed()
						{
							OrderId = message.OrderId,
							StoreId = message.StoreId,
							Error = s
						});
					}
				).ConfigureAwait(false);
		}
	}
}

