using MrD.Contracts.Events;
using NServiceBus;
using PoS.Contracts.Commands;
using System.Threading.Tasks;
using MrD.Contracts.Commands;

namespace AggregatorIntegrator.Sagas
{
    public class MrDOrderSaga : Saga<MrDData>,
                                IAmStartedByMessages<MrDOrderReceived>,
								IHandleMessages<MrDOrderCreated>,
                                IHandleMessages<MrDPlaceOrderFailed>,
								IHandleMessages<MrDOrderAccepted>,
                                IHandleMessages<MrDOrderAcceptFailed>
	{
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<MrDData> mapper)
        {
            mapper.ConfigureMapping<MrDOrderReceived>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<MrDPlaceOrderFailed>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
            mapper.ConfigureMapping<MrDOrderCreated>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
			mapper.ConfigureMapping<MrDOrderAccepted>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
			mapper.ConfigureMapping<MrDOrderAcceptFailed>(message => message.OrderId).ToSaga(sagaData => sagaData.OrderId);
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

        public async Task Handle(MrDOrderCreated message, IMessageHandlerContext context)
        {
	        await context.Send(new MrDAcceptOrder { OrderId = message.OrderId, StoreId = message.StoreId});
        }

        public Task Handle(MrDOrderAccepted message, IMessageHandlerContext context)
        {
			MarkAsComplete();
			return Task.CompletedTask;
        }

        public Task Handle(MrDOrderAcceptFailed message, IMessageHandlerContext context)
        {
			MarkAsComplete();
			return Task.CompletedTask;
		}
	}
}
