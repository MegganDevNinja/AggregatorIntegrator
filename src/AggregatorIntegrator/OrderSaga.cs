using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using Bolt.Contracts.Commands;
using MrD.Contracts.Commands;
using NServiceBus;
using Tracing.Contracts;
using UberEats.Contracts.Commands;
using Pos = PoS.Contracts.Events;

namespace AggregatorIntegrator
{
	public class OrderSaga : Saga<OrderData>,
								IAmStartedByMessages<PlaceOrder>,
								IHandleMessages<OrderPlaced>,
								IHandleMessages<Pos.OrderPlaced>,
								IHandleMessages<Pos.OrderAbandoned>,
								IHandleMessages<OrderConfirmed>,
								IHandleMessages<OrderConfirmedFailed>,
								IHandleMessages<OrderDeclined>,
								IHandleMessages<OrderDeclinedFailed>,
								IHandleMessages<OrderCompleted>,
								IHandleMessages<AbortOrder>,
								IHandleTimeouts<OrderTimedOut>

	{
		protected override void ConfigureHowToFindSaga(SagaPropertyMapper<OrderData> mapper)
		{
			mapper.MapSaga(sagaData => sagaData.OrderId)
				.ToMessage<PlaceOrder>(message => message.OrderId)
				.ToMessage<Pos.OrderPlaced>(message => message.OrderId)
				.ToMessage<Pos.OrderAbandoned>(message => message.OrderId)
				.ToMessage<OrderConfirmed>(message => message.OrderId)
				.ToMessage<OrderConfirmedFailed>(message => message.OrderId)
				.ToMessage<OrderDeclined>(message => message.OrderId)
				.ToMessage<OrderDeclinedFailed>(message => message.OrderId)
				.ToMessage<OrderPlaced>(message => message.OrderId)
				.ToMessage<OrderCompleted>(message => message.OrderId)
				.ToMessage<OrderTimedOut>(message => message.OrderId);
		}

		private static ICommand ConfirmOrderWithAggregator(string orderId, string storeId, OrderAggregator aggregator) =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDConfirmOrder() { OrderId = orderId },
				OrderAggregator.Bolt => new BoltAcceptOrder() { OrderId = orderId, StoreId = storeId },
				OrderAggregator.UberEats => new UberConfirmOrder() { OrderId = orderId, StoreId = storeId },
				_ => throw new NotImplementedException()
			};

		private static ICommand DeclineOrderWithAggregator((string orderId, string storeId) detail, OrderAggregator aggregator) =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDDeclineOrder() { OrderId = detail.orderId},
				OrderAggregator.UberEats => new UberDeclineOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				OrderAggregator.Bolt => new BoltRejectOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				_ => throw new NotImplementedException("Still need to do these")
			};
		
		public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
		{
			await RequestTimeout<OrderTimedOut>(context, TimeSpan.FromMinutes(10));

			Data.Aggregator = message.Aggregator;
			Data.StoreId = message.StoreId;
			Data.OrderId = message.OrderId;

			switch(message.Aggregator)
			{
				case OrderAggregator.MrD:
					await context.Send(new MrDPlaceOrder()
					{
						OrderId = message.OrderId,
						NotificationEndpoint = message.NotificationEndpoint,
					});
					break;
				case OrderAggregator.UberEats:
					await context.Send(new UberPlaceOrder() { OrderId = message.OrderId });
					break;
				case OrderAggregator.Bolt:
					await context.Send(() => new BoltPlaceOrder() { OrderId = message.OrderId });
					break;
			}
		}

		public async Task Handle(OrderPlaced message, IMessageHandlerContext context)
		{
			await Trace(message.OrderId, message, OrderStatus.Received, message.Aggregator, context);
			await context.SendLocal(new PoS.Contracts.Commands.PlaceOrder() { OrderId = message.OrderId});
		}

		public async Task Handle(Pos.OrderPlaced message, IMessageHandlerContext context)
		{
			await Trace(message.OrderId, message, OrderStatus.SentToPoS, Data.Aggregator, context);
			await context.Send(ConfirmOrderWithAggregator(
				message.OrderId,
				message.StoreId,
				Data.Aggregator));
		}

		public async Task Handle(Pos.OrderAbandoned message, IMessageHandlerContext context)
		{
			await Trace(message.OrderId, message, OrderStatus.FailedSentToPoS, Data.Aggregator, context);
			await context.Send(DeclineOrderWithAggregator((message.OrderId, message.StoreId), Data.Aggregator));
		}

		public async Task Handle(OrderConfirmed message, IMessageHandlerContext context)
		{
			await Trace(message.OrderId, message, OrderStatus.Confirmed, message.Aggregator, context);
			await context.Publish(new OrderCompleted() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = Data.Aggregator });
		}

		public async Task Handle(OrderConfirmedFailed message, IMessageHandlerContext context)
		{
			await Trace(message.OrderId, message, OrderStatus.ConfirmationFailed, message.Aggregator, context);
			MarkAsComplete();
		}

		public async Task Handle(OrderDeclined message, IMessageHandlerContext context)
		{
			await Trace(message.OrderId, message, OrderStatus.Declined, message.Aggregator, context);
			MarkAsComplete();
		}

		public async Task Handle(OrderDeclinedFailed message, IMessageHandlerContext context)
		{
			await Trace(message.OrderId, message, OrderStatus.DeclineFailed, message.Aggregator, context);
			MarkAsComplete();
		}

		public async Task Timeout(OrderTimedOut state, IMessageHandlerContext context)
		{
			await Trace(Data.OrderId, state, OrderStatus.TimedOut, Data.Aggregator, context);
			await context.Send(DeclineOrderWithAggregator((Data.OrderId, Data.StoreId), Data.Aggregator));
		}

		public async Task Handle(AbortOrder message, IMessageHandlerContext context)
		{
			await context.Send(DeclineOrderWithAggregator((Data.OrderId, Data.StoreId), Data.Aggregator));
		}

		public async Task Handle(OrderCompleted message, IMessageHandlerContext context)
		{
			await Trace(message.OrderId, message, OrderStatus.Complete, message.Aggregator, context);
			MarkAsComplete();
		}

		private async Task Trace(string orderId, object data, OrderStatus orderStatus, OrderAggregator orderAggregator, IMessageHandlerContext context)
		{
			await context.Publish(new OrderStatusChanged() { OrderId = orderId, OrderStatus = orderStatus });
			await context.Publish(new LogItem(orderId, data, orderStatus, orderAggregator));
		}
	}
}
