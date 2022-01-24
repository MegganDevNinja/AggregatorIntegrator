using AggregatorIntegrator.Contracts.Events;
using NServiceBus;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using System;
using System.Threading.Tasks;

namespace AggregatorIntegrator
{
    public class OrderSaga : Saga<OrderData>,
                                IAmStartedByMessages<OrderReceived>,
                                IHandleMessages<OrderCreated>,
                                IHandleMessages<OrderFailed>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<OrderData> mapper)
        {
            mapper.ConfigureMapping<OrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<OrderCreated>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<OrderFailed>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public async Task Handle(OrderReceived message, IMessageHandlerContext context)
        {
            await context.Send(new CreateOrder
            {
                OrderId = message.OrderId
            });
        }

        public Task Handle(OrderCreated message, IMessageHandlerContext context)
        {
            Console.WriteLine("All is well");
            return Task.CompletedTask;
        }

        public Task Handle(OrderFailed message, IMessageHandlerContext context)
        {
            Console.WriteLine("Something went wrong");
            return Task.CompletedTask;
        }
    }
}
