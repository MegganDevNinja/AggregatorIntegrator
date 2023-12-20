using System;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using NServiceBus;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;
using UberEats.Exceptions;

namespace UberEats.Handlers
{
	public class ConfirmOrderHandler : IHandleMessages<ConfirmOrder>
	{
		private readonly UberService _uberEatsService;

		public ConfirmOrderHandler(UberService uberEatsService)
		{
			_uberEatsService = uberEatsService;
		}

		public async Task Handle(ConfirmOrder message, IMessageHandlerContext context)
		{
			await _uberEatsService.OrderPlaced(message.OrderId)
				.Match(
				() => context.Publish(new UberOrderConfirmed() { OrderId = message.OrderId, DisplayId = message.DisplayId, StoreId = message.StoreId}),
				async s =>
				{
					await context.Publish(new UberOrderConfirmedFailed() 
					{ 
						OrderId = message.OrderId, 
						DisplayId = message.DisplayId, 
						StoreId = message.StoreId,
						Error = s
					});
				}
			).ConfigureAwait(false);
		}
	}
}
