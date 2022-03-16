using System;
using NServiceBus;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using Bolt.Contracts.Commands;
using MrD.Contracts.Commands;
using Aggregator = AggregatorIntegrator.Contracts.Events;
using Pos = PoS.Contracts.Events;

namespace AggregatorIntegrator
{
    public class OrderSaga : Saga<OrderData>,
								IAmStartedByMessages<PlaceOrder>,

								IHandleMessages<Aggregator.OrderPlaced>,
								IHandleMessages<Aggregator.OrderRejected>,

								IHandleMessages<Pos.OrderPlaced>,
								IHandleMessages<Pos.OrderRejected>,

								IHandleMessages<Aggregator.OrderCompleted>

    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<OrderData> mapper)
        {
	        mapper.MapSaga(sagaData => sagaData.OrderId)
		        .ToMessage<PlaceOrder>(message => message.OrderId)
		        .ToMessage<Pos.OrderPlaced>(message => message.OrderId)
		        .ToMessage<Pos.OrderRejected>(message => message.OrderId)
		        .ToMessage<Aggregator.OrderPlaced>(message => message.OrderId)
		        .ToMessage<Aggregator.OrderRejected>(message => message.OrderId)
		        .ToMessage<Aggregator.OrderCompleted>(message => message.OrderId);
        }

        public Task Handle(PlaceOrder message, IMessageHandlerContext context)
        {
	        Data.Aggregator = message.Aggregator;

	        return context.Send(PlaceOrderWithAggregator(message.OrderId,message.Aggregator));
        }

        private static ICommand PlaceOrderWithAggregator(string orderId, OrderAggregator aggregator) => aggregator switch
        {
	        OrderAggregator.MrD => new MrDPlaceOrder() { OrderId = orderId },
	        OrderAggregator.Bolt => new BoltPlaceOrder() { OrderId = orderId },
	        _ => throw new NotImplementedException()
        };

        private static ICommand ConfirmOrderWithAggregator(string orderId, string storeId, OrderAggregator aggregator) =>
	        aggregator switch
	        {
		        OrderAggregator.MrD => new MrDConfirmOrder() { OrderId = orderId, StoreId = storeId},
		        OrderAggregator.Bolt => new BoltConfirmOrder() { OrderId = orderId },
		        _ => throw new NotImplementedException()
	        };

        public Task Handle(Pos.OrderPlaced message, IMessageHandlerContext context)
        {
	        return context.Send(ConfirmOrderWithAggregator(
		        message.OrderId, 
		        message.StoreId, 
		        Data.Aggregator));
        }

        public Task Handle(Pos.OrderRejected message, IMessageHandlerContext context)
        {
	        throw new NotImplementedException();
        }

        public Task Handle(Aggregator.OrderPlaced message, IMessageHandlerContext context)
        {
	        return context.Send(new PoS.Contracts.Commands.PlaceOrder() { OrderId = message.OrderId });
        }

		public Task Handle(Aggregator.OrderRejected message, IMessageHandlerContext context)
		{
			throw new NotImplementedException();
		}

		public Task Handle(Aggregator.OrderCompleted message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return Task.CompletedTask;
		}
	}
}
