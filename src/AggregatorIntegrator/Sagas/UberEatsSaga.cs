using NServiceBus;
using PoS.Contracts.Commands;
using System.Threading.Tasks;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

namespace AggregatorIntegrator.Sagas
{
    internal class UberEatsSaga: Saga<UberEatsData>,
                                IAmStartedByMessages<UberEatsOrderReceived>,
                                IHandleMessages<UberEatsPlaceOrderFailed>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<UberEatsData> mapper)
        {
            mapper.ConfigureMapping<UberEatsOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<UberEatsPlaceOrderFailed>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public async Task Handle(UberEatsOrderReceived message, IMessageHandlerContext context)
        {
            // get order details
            await context.Send(new GetUberEatsOrder
            {
                Id = message.OrderId
            });
        }

        public async Task Handle(UberEatsOrderRetrieved message, IMessageHandlerContext context)
        {
            await context.Send(new CreateOrder
            {

            });
        }

        public Task Handle(UberEatsPlaceOrderFailed message, IMessageHandlerContext context)
        {
            //call deny order
            return Task.CompletedTask;
        }
    }
}
