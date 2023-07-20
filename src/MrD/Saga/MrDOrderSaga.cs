using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Sagas;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
using NServiceBus;

namespace MrD.Saga
{
	public class MrDOrderSaga : Saga<MrDData>,
								IAmStartedByMessages<MrDOrderPlaced>,

								IHandleMessages<MrDConfirmOrder>,
								IHandleMessages<MrDDeclineOrder>,

								IHandleMessages<MrDOrderConfirmed>,
								IHandleMessages<MrDOrderConfirmedFailed>,

								IHandleMessages<MrDOrderDeclined>,
								IHandleMessages<MrDOrderDeclinedFailed>
	{
		protected override void ConfigureHowToFindSaga(SagaPropertyMapper<MrDData> mapper)
		{
			mapper.MapSaga(saga => saga.OrderId)
				.ToMessage<MrDOrderPlaced>(message => message.OrderId)
				.ToMessage<MrDConfirmOrder>(message => message.OrderId)
				.ToMessage<MrDDeclineOrder>(message => message.OrderId)
				.ToMessage<MrDConfirmOrder>(message => message.OrderId)
				.ToMessage<MrDOrderConfirmed>(message => message.OrderId)
				.ToMessage<MrDOrderConfirmedFailed>(message => message.OrderId)
				.ToMessage<MrDOrderDeclined>(message => message.OrderId)
				.ToMessage<MrDOrderDeclinedFailed>(message => message.OrderId);
		}

		public Task Handle(MrDOrderPlaced message, IMessageHandlerContext context)
		{
			context.Publish(TraceOrder(OrderStatus.FailedSentToPoS));
			MarkAsComplete();
			return context.Publish(new AggregatorIntegrator.Contracts.Events.OrderPlaced() { OrderId = message.OrderId, Aggregator = OrderAggregator.MrD });
		}
		public Task Handle(MrDConfirmOrder message, IMessageHandlerContext context)
		{
			return context.SendLocal(new ConfirmOrder() { OrderId = message.OrderId, StoreId = message.StoreId });
		}
		public Task Handle(MrDDeclineOrder message, IMessageHandlerContext context)
		{
			return context.SendLocal(new DeclineOrder() { OrderId = message.OrderId, StoreId = message.StoreId });
		}

		public Task Handle(MrDOrderConfirmed message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return context.Publish(new AggregatorIntegrator.Contracts.Events.OrderConfirmed() {OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = OrderAggregator.MrD });
		}

		public Task Handle(MrDOrderConfirmedFailed message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return context.Publish(new AggregatorIntegrator.Contracts.Events.OrderConfirmedFailed() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = OrderAggregator.MrD });
		}

		public Task Handle(MrDOrderDeclined message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return context.Publish(new AggregatorIntegrator.Contracts.Events.OrderDeclined() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = OrderAggregator.MrD });
		}

		public Task Handle(MrDOrderDeclinedFailed message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return context.Publish(new AggregatorIntegrator.Contracts.Events.OrderDeclinedFailed() { OrderId = message.OrderId, StoreId = message.StoreId,Aggregator = OrderAggregator.MrD });
		}
	}
}
