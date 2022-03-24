using System.Threading.Tasks;
using Bolt.Contracts.Commands;
using Bolt.Contracts.Events;
using NServiceBus;

using Aggregator = AggregatorIntegrator.Contracts.Events;

namespace AggregatorIntegrator.Sagas
{
    internal class BoltSaga : Saga<BoltData>,
                                IAmStartedByMessages<BoltPlaceOrder>,

								IHandleMessages<BoltOrderPlaced>,
								IHandleMessages<BoltOrderRejected>,
								
								IHandleMessages<BoltOrderConfirmed>,
                                IHandleMessages<BoltOrderDeclined>
	{
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<BoltData> mapper)
        {
	        mapper.MapSaga(saga => saga.OrderId)
		        .ToMessage<BoltPlaceOrder>(m => m.OrderId)
		        .ToMessage<BoltOrderPlaced>(m => m.OrderId)
		        .ToMessage<BoltOrderRejected>(m => m.OrderId)
		        .ToMessage<BoltOrderConfirmed>(m => m.OrderId)
		        .ToMessage<BoltOrderDeclined>(m => m.OrderId);
        }


        public Task Handle(BoltPlaceOrder message, IMessageHandlerContext context)
        {
	        return context.Publish(new BoltOrderPlaced(){OrderId = message.OrderId});
        }

        public Task Handle(BoltOrderPlaced message, IMessageHandlerContext context)
        {
	        return context.Publish(new Aggregator.OrderPlaced() { OrderId = message.OrderId });
        }

        public Task Handle(BoltOrderRejected message, IMessageHandlerContext context)
        {
	        throw new System.NotImplementedException();
        }

        public Task Handle(BoltOrderConfirmed message, IMessageHandlerContext context)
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
