using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Events;
using CSharpFunctionalExtensions;
using NServiceBus;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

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
				() =>
				{
					if(message.IsTsStore)
					{
						return context.Publish(new OrderConfirmed
						{
							OrderId = message.OrderId,
							Aggregator = OrderAggregator.UberEats,
							StoreId = message.StoreId,
							DisplayId = message.DisplayId
						});
					}
					else
					{
						return context.Publish(new UberOrderConfirmed() { OrderId = message.OrderId, DisplayId = message.DisplayId, StoreId = message.StoreId });
					}
				},
				async s =>
				{
					await context.Publish(new OrderConfirmedFailed() 
					{ 
						OrderId = message.OrderId, 
						DisplayId = message.DisplayId,
						Aggregator = OrderAggregator.UberEats,
						StoreId = message.StoreId,
						Error = s
					});
				}
			).ConfigureAwait(false);
		}
	}
}
