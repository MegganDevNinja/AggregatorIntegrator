using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Events;
using Bolt.Contracts.Commands;
using CSharpFunctionalExtensions;
using NServiceBus;

namespace Bolt.Handlers
{
	public class BoltAcceptOrderHandler : IHandleMessages<BoltAcceptOrder>
    {
		private readonly BoltService _boltService;

		public BoltAcceptOrderHandler(BoltService boltService)
		{
			_boltService = boltService;
		}

        public async Task Handle(BoltAcceptOrder message, IMessageHandlerContext context)
        {
			await _boltService.AcceptOrder(message.OrderId, message.StoreId)
				.Match(() => context.Publish(new OrderConfirmed() { OrderId = message.OrderId }),
					result => context.Publish(new OrderConfirmedFailed() { OrderId = message.OrderId })
				).ConfigureAwait(false);
        }
    }
}
