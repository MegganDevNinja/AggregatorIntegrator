using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using NServiceBus;
using System.Threading.Tasks;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

namespace AggregatorIntegrator.Sagas
{
    internal class UberEatsSaga: Saga<UberEatsData>,
                                IAmStartedByMessages<UberEatsStartOrder>,
                                IHandleMessages<UberEatsOrderRetrieved>,
                                IHandleMessages<UberEatsPlaceOrder>,
								IHandleMessages<UberConfirmOrder>,
                                IHandleMessages<UberEatsPlaceOrderFailed>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<UberEatsData> mapper)
		{
			mapper.MapSaga(sagaData => sagaData.OrderId)
				.ToMessage<UberEatsStartOrder>(message => message.OrderId)
				.ToMessage<UberEatsOrderRetrieved>(message => message.OrderId)
				.ToMessage<UberEatsPlaceOrder>(message => message.OrderId)
				.ToMessage<UberConfirmOrder>(message => message.OrderId)
				.ToMessage<UberEatsPlaceOrderFailed>(message => message.OrderId);
        }

		public async Task Handle(UberEatsStartOrder message, IMessageHandlerContext context)
		{
			// get order details
			await context.Send(new GetUberEatsOrder
			{
				Id = message.OrderId
			});
		}

        public async Task Handle(UberEatsOrderRetrieved message, IMessageHandlerContext context)
        {
            await context.Send(new PlaceOrder
            {
				OrderId = message.OrderId,
				StoreId = message.StoreId,
				Aggregator = Contracts.OrderAggregator.UberEats
            });
		}

		public Task Handle(UberEatsPlaceOrder message, IMessageHandlerContext context)
		{
			return context.Publish(new OrderPlaced() { OrderId = message.OrderId });
		}

		public Task Handle(UberConfirmOrder message, IMessageHandlerContext context)
		{
			return context.Send(new AcceptOrder() { OrderId = message.OrderId, StoreId = message.StoreId });
		}

		public Task Handle(UberEatsPlaceOrderFailed message, IMessageHandlerContext context)
        {
            //call deny order
            return Task.CompletedTask;
        }
	}
}
