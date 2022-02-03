using AggregatorIntegrator.Contracts.Events;
using NServiceBus;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Sagas
{
    internal class UberEatsSaga: Saga<UberEatsData>,
                                IAmStartedByMessages<UberEatsOrderReceived>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<UberEatsData> mapper)
        {
            mapper.ConfigureMapping<UberEatsOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public async Task Handle(UberEatsOrderReceived message, IMessageHandlerContext context)
        {
            await context.Send(new CreateOrder
            {
                OrderId = message.OrderId
            });
        }
    }
}
