using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using Monitoring.Contracts;
using NServiceBus;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

namespace AggregatorIntegrator.Sagas
{
	internal class UberEatsSaga: Saga<UberEatsData>,
                                IAmStartedByMessages<UberEatsStartOrder>,
                                IHandleMessages<UberEatsOrderRetrieved>,
                                IHandleMessages<UberEatsOrderNotRetrieved>,
                                IHandleMessages<UberEatsPlaceOrder>,
								IHandleMessages<UberConfirmOrder>,
                                IHandleMessages<UberEatsPlaceOrderFailed>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<UberEatsData> mapper)
		{
			mapper.MapSaga(sagaData => sagaData.OrderId)
				.ToMessage<UberEatsStartOrder>(message => message.OrderId)
				.ToMessage<UberEatsOrderRetrieved>(message => message.OrderId)
				.ToMessage<UberEatsOrderNotRetrieved>(message => message.OrderId)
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
				Aggregator = OrderAggregator.UberEats
            });
		}

		public async Task Handle(UberEatsOrderNotRetrieved message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(nameof(OrderAggregator.UberEats), message.OrderId, null, OrderStatus.NotRetrieved);
			await context.Publish(logItem);
			await context.Send(new UberDeclineOrder() { OrderId = message.OrderId });
		}

		public Task Handle(UberEatsPlaceOrder message, IMessageHandlerContext context)
		{
			throw new NotImplementedException();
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
