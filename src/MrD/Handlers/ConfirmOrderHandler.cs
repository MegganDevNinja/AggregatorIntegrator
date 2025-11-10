using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Events;
using CSharpFunctionalExtensions;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
using MrD.Exceptions;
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
			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;

			await _mrDService.OrderPlaced(message.NotificationEndpoint)
				.Match(
					() =>
					{
						if (message.IsTsStore)
						{
							return context.Publish(new OrderConfirmed
							{
								OrderId = message.OrderId,
								Aggregator = OrderAggregator.MrD,
								StoreId = message.StoreId
							});
						}
						else
						{
							return context.Publish(new MrDOrderConfirmed()
							{
								OrderId = message.OrderId,
								StoreId = message.StoreId
							});
						}
					},
					 async s =>
					{
						if (retryCount < 2)
							throw new ForceRetryException();

						await context.Publish(new OrderConfirmedFailed()
						{
							OrderId = message.OrderId,
							StoreId = message.StoreId,
							Aggregator = OrderAggregator.MrD,
							Error = s
						});
					}
				).ConfigureAwait(false);
		}

	}
}
