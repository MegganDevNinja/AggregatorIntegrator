using MrD.Contracts.Commands;
using MrD.Contracts.Events;
using NServiceBus;
using PoS.Contracts.Commands;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Sagas
{
    public class MrDOrderSaga : Saga<MrDData>,
                                IAmStartedByMessages<MrDOrderReceived>,
                                IHandleMessages<MrDPlaceOrderFailed>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<MrDData> mapper)
        {
            mapper.ConfigureMapping<MrDOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<MrDPlaceOrderFailed>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public async Task Handle(MrDOrderReceived message, IMessageHandlerContext context)
        {
            await context.Send(new CreateOrder
            {
                OrderId = message.OrderId
            });
        }

        public Task Handle(MrDPlaceOrderFailed message, IMessageHandlerContext context)
        {
            // somehow inform user order failed and MrD should be contacted
            MarkAsComplete();
            return Task.CompletedTask;
        }
    }
}
