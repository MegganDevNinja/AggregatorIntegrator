using AggregatorIntegrator.Sagas;
using Bolt.Contracts.Commands;
using Bolt.Contracts.Events;
using NServiceBus;
using PoS.Contracts.Commands;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Saga
{
    internal class BoltSaga : Saga<BoltData>,
                                IAmStartedByMessages<BoltOrderReceived>,
                                IHandleMessages<BoltPlaceOrderFailed>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<BoltData> mapper)
        {
            mapper.ConfigureMapping<BoltOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<BoltPlaceOrderFailed>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public async Task Handle(BoltOrderReceived message, IMessageHandlerContext context)
        {
            await context.Send(new CreateOrder
            {
                OrderId = message.OrderId
            });
        }

        public async Task Handle(BoltPlaceOrderFailed message, IMessageHandlerContext context)
        {
            await context.Send(new BoltRejectOrder
            {
                OrderId = message.OrderId
            });
        }
    }
}
