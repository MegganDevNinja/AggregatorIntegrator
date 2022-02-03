using AggregatorIntegrator.Contracts.Events;
using NServiceBus;
using PoS.Contracts.Commands;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Sagas
{
    public class MrDOrderSaga : Saga<MrDData>,
                                IAmStartedByMessages<MrDOrderReceived>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<MrDData> mapper)
        {
            mapper.ConfigureMapping<MrDOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public async Task Handle(MrDOrderReceived message, IMessageHandlerContext context)
        {
            await context.Send(new CreateOrder
            {
                OrderId = message.OrderId
            });
        }
    }
}
