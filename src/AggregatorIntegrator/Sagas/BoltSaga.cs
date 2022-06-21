using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Events;
using Bolt.Contracts.Commands;
using Bolt.Contracts.Events;
using NServiceBus;

using Aggregator = AggregatorIntegrator.Contracts.Events;

namespace AggregatorIntegrator.Sagas
{
    internal class BoltSaga : Saga<BoltData>,
                                IAmStartedByMessages<BoltPlaceOrder>,

								IHandleMessages<BoltOrderRejected>,
								
								IHandleMessages<BoltOrderAccepted>,
								IHandleMessages<OrderConfirmedFailed>,
								IHandleMessages<BoltOrderDeclined>
	{
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<BoltData> mapper)
        {
	        mapper.MapSaga(saga => saga.OrderId)
		        .ToMessage<BoltPlaceOrder>(m => m.OrderId)
		        .ToMessage<BoltOrderRejected>(m => m.OrderId)
		        .ToMessage<BoltOrderAccepted>(m => m.OrderId)
				.ToMessage<OrderConfirmedFailed>(m => m.OrderId)
				.ToMessage<BoltOrderDeclined>(m => m.OrderId);
        }


        public Task Handle(BoltPlaceOrder message, IMessageHandlerContext context)
		{
			return context.Publish(new Aggregator.OrderPlaced() { OrderId = message.OrderId });
		}

		public Task Handle(BoltOrderRejected message, IMessageHandlerContext context)
        {
	        throw new System.NotImplementedException();
        }

		public Task Handle(OrderConfirmedFailed message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return Task.CompletedTask;
		}

		public Task Handle(BoltOrderAccepted message, IMessageHandlerContext context)
        {
			MarkAsComplete();
			return context.Publish(new Aggregator.OrderCompleted(){OrderId = message.OrderId});
		}

        public Task Handle(BoltOrderDeclined message, IMessageHandlerContext context)
        {
			MarkAsComplete();
			return context.Publish(new Aggregator.OrderCompleted() { OrderId = message.OrderId });
		}
	}
}
