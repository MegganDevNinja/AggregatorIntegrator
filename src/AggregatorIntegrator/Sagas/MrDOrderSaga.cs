using MrD.Contracts.Events;
using NServiceBus;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Events;
using MrD.Contracts.Commands;
using Aggregator = AggregatorIntegrator.Contracts.Events;

namespace AggregatorIntegrator.Sagas
{
	public class MrDOrderSaga : Saga<MrDData>,
								IAmStartedByMessages<MrDPlaceOrder>,

								IHandleMessages<MrDConfirmOrder>,
								IHandleMessages<MrDDeclineOrder>,

								IHandleMessages<OrderConfirmed>,
								IHandleMessages<OrderConfirmedFailed>,

								IHandleMessages<OrderDeclined>,
								IHandleMessages<OrderDeclinedFailed>

	{

		protected override void ConfigureHowToFindSaga(SagaPropertyMapper<MrDData> mapper)
		{
			mapper.MapSaga(saga => saga.OrderId)
				.ToMessage<MrDPlaceOrder>(message => message.OrderId)
				.ToMessage<MrDConfirmOrder>(message => message.OrderId)
				.ToMessage<MrDDeclineOrder>(message => message.OrderId)
				.ToMessage<OrderConfirmed>(message => message.OrderId)
				.ToMessage<OrderDeclined>(message => message.OrderId)
				.ToMessage<OrderDeclinedFailed>(message => message.OrderId)
				.ToMessage<OrderConfirmedFailed>(message => message.OrderId);

		}
		private Task OrderDeclinedCompleted(string orderId, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return context.Publish(new OrderCompleted(){OrderId = orderId});
		}

		public Task Handle(MrDPlaceOrder message, IMessageHandlerContext context)
		{
			return context.Publish(new Aggregator.OrderPlaced() { OrderId = message.OrderId });
		}

		public Task Handle(OrderConfirmed message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return context.Publish(new OrderCompleted(){OrderId = message.OrderId});
		}

		public Task Handle(OrderConfirmedFailed message, IMessageHandlerContext context)
		{
			return OrderDeclinedCompleted(message.OrderId, context);
		}

		public Task Handle(OrderDeclined message, IMessageHandlerContext context)
		{
			return OrderDeclinedCompleted(message.OrderId, context);
		}

		public Task Handle(OrderDeclinedFailed message, IMessageHandlerContext context)
		{
			return OrderDeclinedCompleted(message.OrderId, context);
		}

		public Task Handle(MrDConfirmOrder message, IMessageHandlerContext context)
		{
			return context.Send(new ConfirmOrder() { OrderId = message.OrderId, StoreId = message.StoreId });
		}

		public Task Handle(MrDDeclineOrder message, IMessageHandlerContext context)
		{
			return context.Send(new DeclineOrder() { OrderId = message.OrderId, StoreId = message.StoreId });
		}
		
	}
}
