using AggregatorIntegrator.Contracts;
using Bolt.Contracts.Events;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
using NServiceBus;
using PoS.Contracts.Events;
using System;
using System.Threading.Tasks;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

namespace AggregatorIntegrator
{
    public class OrderSaga : Saga<OrderData>,
                                IAmStartedByMessages<MrDOrderReceived>,
                                IAmStartedByMessages<BoltOrderReceived>,
                                IAmStartedByMessages<UberEatsOrderReceived>,
                                IHandleMessages<OrderCreated>,
                                IHandleMessages<OrderFailed>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<OrderData> mapper)
        {
            mapper.ConfigureMapping<UberEatsOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<MrDOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<BoltOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<OrderCreated>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<OrderFailed>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public Task Handle(UberEatsOrderReceived message, IMessageHandlerContext context)
        {
            Data.Aggregator = OrderAggregator.UberEats;
            return Task.CompletedTask;
        }

        public Task Handle(MrDOrderReceived message, IMessageHandlerContext context)
        {
            Data.Aggregator = OrderAggregator.MrD;
            return Task.CompletedTask;
        }

        public Task Handle(BoltOrderReceived message, IMessageHandlerContext context)
        {
			
            Data.Aggregator = OrderAggregator.Bolt;
            return Task.CompletedTask;
        }

        public async Task Handle(OrderCreated message, IMessageHandlerContext context)
        {
            await context.Publish(GetSpecificOrderCompleted(Data.Aggregator, message));
			MarkAsComplete();
        }

        public async Task Handle(OrderFailed message, IMessageHandlerContext context)
        {
            Console.WriteLine("Things have gone wrong");

            await context.Publish(GetSpecificFail(Data.Aggregator, message.OrderId));

            MarkAsComplete();
        }

        private static IEvent GetSpecificOrderCompleted(OrderAggregator orderAggregator, OrderCreated orderCreated) =>
	        orderAggregator switch
	        {
		        OrderAggregator.MrD => new MrDOrderCreated()
		        {
			        OrderId = orderCreated.OrderId, 
			        StoreId = orderCreated.StoreId
		        }
	        };

        private static object GetSpecificFail(OrderAggregator aggregator, string orderId) => aggregator switch
        {
            OrderAggregator.MrD => new MrDPlaceOrderFailed { OrderId = orderId },
            OrderAggregator.UberEats => new UberEatsPlaceOrderFailed { OrderId = orderId },
            OrderAggregator.Bolt => new BoltPlaceOrderFailed { OrderId = orderId }
        };
    }
}
