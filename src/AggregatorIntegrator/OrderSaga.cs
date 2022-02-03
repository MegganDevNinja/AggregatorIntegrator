using NServiceBus;
using PoS.Contracts.Events;
using System;
using System.Threading.Tasks;

namespace AggregatorIntegrator
{
    internal class OrderSaga : Saga<OrderData>,
                                IAmStartedByMessages<OrderCreated>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<OrderData> mapper)
        {
            mapper.ConfigureMapping<OrderCreated>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public Task Handle(OrderCreated message, IMessageHandlerContext context)
        {
            Console.WriteLine("All is well");
            return Task.CompletedTask;
        }
    }
}
