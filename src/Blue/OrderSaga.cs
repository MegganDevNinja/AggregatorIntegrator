using Blue.Contracts.Events;
using NServiceBus;
using System;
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

        public Task Handle(OrderReceived message, IMessageHandlerContext context)
        {
            throw new NotImplementedException();
        }
    }
}
