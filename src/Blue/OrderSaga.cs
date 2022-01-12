using Blue.Contracts.Events;
using NServiceBus;
using PoS.Contracts.Commands;
using System.Threading.Tasks;

namespace Blue
{
    public class OrderSaga : Saga<OrderData>,
                                IAmStartedByMessages<OrderReceived>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<OrderData> mapper)
        {
            mapper.ConfigureMapping<OrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
        }

        public async Task Handle(OrderReceived message, IMessageHandlerContext context)
        {
            await context.Send(new CreateOrder
            {
                OrderId = message.OrderId
            });
        }
    }
}
