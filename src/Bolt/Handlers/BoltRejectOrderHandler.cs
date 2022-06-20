using AggregatorIntegrator.Contracts.Events;
using Bolt.Contracts.Commands;
using CSharpFunctionalExtensions;
using NServiceBus;
using System.Threading.Tasks;

namespace Bolt.Handlers
{
	internal class BoltRejectOrderHandler : IHandleMessages<BoltRejectOrder>
	{
		private readonly BoltService _boltService;

		public BoltRejectOrderHandler(BoltService boltService)
		{
			_boltService = boltService;
		}

		public async Task Handle(BoltRejectOrder message, IMessageHandlerContext context) =>
			await _boltService.RejectOrder(message.OrderId, message.StoreId)
				.Match(() => context.Publish(new OrderDeclined { OrderId = message.OrderId }),
					result => context.Publish(new OrderDeclinedFailed { OrderId = message.OrderId }))
			.ConfigureAwait(false);
	}
}
