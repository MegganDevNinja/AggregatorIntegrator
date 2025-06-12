using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using NServiceBus;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

namespace UberEats.Saga
{
	public class UberEatsSaga: Saga<UberEatsData>,
                                IAmStartedByMessages<UberPlaceOrder>,

                                IHandleMessages<UberOrderRetrieved>,
                                IHandleMessages<UberOrderRetrievalFailed>,

                                IHandleMessages<UberOrderConfirmed>,
								IHandleMessages<UberOrderConfirmedFailed>,
								
								IHandleMessages<UberOrderDeclined>,
								IHandleMessages<UberOrderDeclinedFailed>,

								IHandleMessages<UberDeclineOrder>,
								IHandleMessages<UberConfirmOrder>
    {
        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<UberEatsData> mapper)
		{
			mapper.MapSaga(sagaData => sagaData.OrderId)
				.ToMessage<UberPlaceOrder>(message => message.OrderId)
				.ToMessage<UberOrderRetrieved>(message => message.OrderId)
				.ToMessage<UberOrderRetrievalFailed>(message => message.OrderId)
				.ToMessage<UberOrderConfirmed>(message => message.OrderId)
				.ToMessage<UberOrderConfirmedFailed>(message => message.OrderId)
				.ToMessage<UberOrderDeclined>(message => message.OrderId)
				.ToMessage<UberDeclineOrder>(message => message.OrderId)
				.ToMessage<UberOrderDeclinedFailed>(message => message.OrderId)
				.ToMessage<UberConfirmOrder>(message => message.OrderId);
        }

		public async Task Handle(UberPlaceOrder message, IMessageHandlerContext context)
		{
			await context.SendLocal(new RetrieveOrder
			{
				Id = message.OrderId
			});
		}
		public async Task Handle(UberDeclineOrder message, IMessageHandlerContext context)
		{
			await context.SendLocal(new DeclineOrder() { OrderId = message.OrderId, StoreId = message.StoreId, ErrorMessage = message.ErrorMessage });
		}

		public async Task Handle(UberConfirmOrder message, IMessageHandlerContext context)
		{
			await context.SendLocal(new ConfirmOrder() { OrderId = message.OrderId, DisplayId = message.DisplayId, StoreId = message.StoreId });
		}

		public async Task Handle(UberOrderRetrieved message, IMessageHandlerContext context)
        {
	        await context.Publish(new AggregatorOrderPlaced
            {
				OrderId = message.OrderId,
				Aggregator = OrderAggregator.UberEats,
				StoreId = message.StoreId,
				DisplayId = message.DisplayId,
				IsTsStore = message.IsTsStore

			});
		}

		public async Task Handle(UberOrderRetrievalFailed message, IMessageHandlerContext context)
		{
			await context.Send(new AbortOrder() 
			{ 
				OrderId = message.OrderId, 
				StoreId = message.StoreId, 
				Aggregator = OrderAggregator.UberEats, 
				ErrorMessage = message.ErrorMessage 
			});
		}

		public async Task Handle(UberOrderConfirmed message, IMessageHandlerContext context)
		{
			await context.Publish(new OrderConfirmed() { OrderId = message.OrderId, DisplayId = message.DisplayId, StoreId = message.StoreId, Aggregator = OrderAggregator.UberEats });
			MarkAsComplete();
		}

		public async Task Handle(UberOrderConfirmedFailed message, IMessageHandlerContext context)
		{
			await context.Publish(new OrderConfirmedFailed() { OrderId = message.OrderId, DisplayId = message.DisplayId, Aggregator = OrderAggregator.UberEats, StoreId = message.StoreId, Error = message.Error});
			MarkAsComplete();
		}

		public async Task Handle(UberOrderDeclined message, IMessageHandlerContext context)
		{
			await context.Publish(new OrderDeclined() { OrderId = message.OrderId, StoreId = message.StoreId, ErrorMessage = message.ErrorMessage, Aggregator = OrderAggregator.UberEats });
			MarkAsComplete();
		}

		public async Task Handle(UberOrderDeclinedFailed message, IMessageHandlerContext context)
		{
			await context.Publish(new OrderDeclinedFailed() { OrderId = message.OrderId, DisplayId = message.DisplayId, Aggregator = OrderAggregator.UberEats, StoreId = message.StoreId, Error = message.Error});
			MarkAsComplete();
		}

	}
}
