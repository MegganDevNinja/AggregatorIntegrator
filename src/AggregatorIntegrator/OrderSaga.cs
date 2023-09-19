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
				.ToMessage<AbortOrder>(message => message.OrderId)
				.ToMessage<OrderTimedOut>(message => message.OrderId);
		}

		private static ICommand ConfirmOrderWithAggregator(string orderId, string displayId, string storeId, OrderAggregator aggregator) =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDConfirmOrder() { OrderId = orderId, StoreId = storeId },
				OrderAggregator.Bolt => new BoltAcceptOrder() { OrderId = orderId, StoreId = storeId },
				OrderAggregator.UberEats => new UberConfirmOrder() { OrderId = orderId, DisplayId = displayId, StoreId = storeId },
				_ => throw new NotImplementedException()
			};

		private static ICommand DeclineOrderWithAggregator((string orderId, string storeId) detail, OrderAggregator aggregator, string displayId = "") =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDDeclineOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				OrderAggregator.UberEats => new UberDeclineOrder() { OrderId = detail.orderId, DisplayId = displayId, StoreId = detail.storeId},
				OrderAggregator.Bolt => new BoltRejectOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				_ => throw new NotImplementedException("Still need to do these")
			};
		
		public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
		{
			await RequestTimeout<OrderTimedOut>(context, TimeSpan.FromMinutes(15));

			Data.Aggregator = message.Aggregator;
			Data.StoreId = message.StoreId;
			Data.OrderId = message.OrderId;

			switch(message.Aggregator)
			{
				case OrderAggregator.MrD:
					await context.Send(new MrDPlaceOrder()
					{
						OrderId = message.OrderId,
						StoreId = message.StoreId,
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
			await Trace(new OrderIdData(message.OrderId), message, OrderStatus.Received, message.Aggregator, nameof(PlaceOrder), context);
		}

		public async Task Handle(OrderPlaced message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.PlacingOrder, message.Aggregator, nameof(OrderPlaced), context);
			await context.Send(new PoS.Contracts.Commands.PlaceOrder() { OrderId = message.OrderId, DisplayId = message.DisplayId});
		}

		public async Task Handle(Pos.OrderPlaced message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.SentToPoS, Data.Aggregator, $"Pos{nameof(Pos.OrderPlaced)}", context);
			await context.Send(ConfirmOrderWithAggregator(
				message.OrderId,
				message.DisplayId,
				message.StoreId,
				Data.Aggregator));
		}

		public async Task Handle(Pos.OrderAbandoned message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.FailedSentToPoS, Data.Aggregator, nameof(Pos.OrderAbandoned), context);
			await context.Send(DeclineOrderWithAggregator((message.OrderId, message.StoreId), Data.Aggregator, message.DisplayId));
		}

		public async Task Handle(OrderConfirmed message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.Confirmed, message.Aggregator, nameof(OrderConfirmed), context);
			await context.Publish(new OrderCompleted() { OrderId = message.OrderId, DisplayId = message.DisplayId, StoreId = message.StoreId, Aggregator = Data.Aggregator });
		}

		public async Task Handle(OrderConfirmedFailed message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.ConfirmationFailed, message.Aggregator, nameof(OrderConfirmedFailed), context);
			await context.Publish(new OrderCompleted() { OrderId = message.OrderId, DisplayId = message.DisplayId, StoreId = message.StoreId, Aggregator = Data.Aggregator });
		}

		public async Task Handle(OrderDeclined message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.Declined, message.Aggregator, nameof(OrderDeclined), context);
			MarkAsComplete();
		}

		public async Task Handle(OrderDeclinedFailed message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.DeclineFailed, message.Aggregator, nameof(OrderDeclinedFailed), context);
			MarkAsComplete();
		}

		public async Task Timeout(OrderTimedOut state, IMessageHandlerContext context)
		{
			state.OrderId = Data.OrderId;
			state.Aggregator = Data.Aggregator;
			state.StoreId = Data.StoreId;

			await Trace(new OrderIdData(Data.OrderId), state, OrderStatus.TimedOut, Data.Aggregator, nameof(OrderTimedOut), context);
			await context.Send(DeclineOrderWithAggregator((Data.OrderId, Data.StoreId), Data.Aggregator));
		}

		public async Task Handle(AbortOrder message, IMessageHandlerContext context)
		{
			await context.Send(DeclineOrderWithAggregator((Data.OrderId, Data.StoreId), Data.Aggregator));
		}

		public async Task Handle(OrderCompleted message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.Complete, message.Aggregator, nameof(OrderCompleted), context);
			MarkAsComplete();
		}

		private async Task Trace(OrderIdData orderIdData, object data, OrderStatus orderStatus, OrderAggregator orderAggregator, string sagaState, IMessageHandlerContext context)
		{
			await Task.WhenAll(context.Publish(new OrderStatusChanged() { OrderId = orderIdData.OrderId, OrderStatus = orderStatus }),
			context.Publish(new LogItem(orderIdData.LogOrderId, data, orderStatus, sagaState, orderAggregator)));
		}
	}
}
