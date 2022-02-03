using AggregatorIntegrator.Contracts.Events;
using AggregatorIntegrator.Sagas;
using NServiceBus;
using PoS.Contracts.Commands;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Saga
{
    internal class BoltSaga : Saga<BoltData>,
                                IAmStartedByMessages<BoltOrderReceived>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<BoltData> mapper)
        {
            mapper.ConfigureMapping<BoltOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public async Task Handle(BoltOrderReceived message, IMessageHandlerContext context)
        {
            await context.Send(new CreateOrder
            {
                OrderId = message.OrderId
            });
        }
    }
}
