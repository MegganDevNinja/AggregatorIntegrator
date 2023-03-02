using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using Bolt.Contracts.Commands;
using Monitoring.Contracts;
using MrD.Contracts.Commands;
using NServiceBus;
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
								IHandleTimeouts<OrderPlaceTimeout>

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
				.ToMessage<OrderCompleted>(message => message.OrderId);
		}

		private static ICommand PlaceOrderWithAggregator(string orderId, OrderAggregator aggregator) => aggregator switch
		{
			OrderAggregator.MrD => new MrDPlaceOrder() { OrderId = orderId },
			OrderAggregator.Bolt => new BoltPlaceOrder() { OrderId = orderId },
			OrderAggregator.UberEats => new UberPlaceOrder() { OrderId = orderId },
			_ => throw new NotImplementedException()
		};

		private static ICommand ConfirmOrderWithAggregator(string orderId, string storeId, OrderAggregator aggregator) =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDConfirmOrder() { OrderId = orderId, StoreId = storeId },
				OrderAggregator.Bolt => new BoltAcceptOrder() { OrderId = orderId, StoreId = storeId },
				OrderAggregator.UberEats => new UberConfirmOrder() { OrderId = orderId },
				_ => throw new NotImplementedException()
			};

		private static ICommand DeclineOrderWithAggregator((string orderId, string storeId) detail, OrderAggregator aggregator) =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDDeclineOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				OrderAggregator.UberEats => new UberDeclineOrder() { OrderId = detail.orderId},
				OrderAggregator.Bolt => new BoltRejectOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				_ => throw new NotImplementedException("Still need to do these")
			};
		
		public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
		{
			await RequestTimeout<OrderPlaceTimeout>(context, TimeSpan.FromMinutes(10));

			Data.Aggregator = message.Aggregator;
			Data.StoreId = message.StoreId;

			await context.Send(PlaceOrderWithAggregator(message.OrderId, message.Aggregator));
		}

		public Task Handle(OrderPlaced message, IMessageHandlerContext context)
		{
			return context.Send(new PoS.Contracts.Commands.PlaceOrder() { OrderId = message.OrderId });
		}

		public Task Handle(Pos.OrderPlaced message, IMessageHandlerContext context)
		{
			return context.Send(ConfirmOrderWithAggregator(
				message.OrderId,
				message.StoreId,
				Data.Aggregator));
		}

		public Task Handle(Pos.OrderAbandoned message, IMessageHandlerContext context)
		{
			return context.Send(DeclineOrderWithAggregator((message.OrderId, message.StoreId), Data.Aggregator));
		}

		public async Task Handle(OrderConfirmed message, IMessageHandlerContext context)
		{
			await context.Publish(new LogItem(nameof(Data.Aggregator), message.OrderId, null, OrderStatus.Confirmed));
			await context.Publish(new OrderCompleted() { OrderId = message.OrderId });
		}

		public async Task Handle(OrderConfirmedFailed message, IMessageHandlerContext context)
		{
			await context.Publish(new LogItem(nameof(Data.Aggregator), message.OrderId, null, OrderStatus.ConfirmationFailed));
			await context.Send(new OrderCompleted() { OrderId = message.OrderId });
			MarkAsComplete();
		}

		public async Task Handle(OrderDeclined message, IMessageHandlerContext context)
		{
			await context.Publish(new LogItem(nameof(Data.Aggregator), message.OrderId, null, OrderStatus.Declined));
			await context.Send(new OrderCompleted() { OrderId = message.OrderId });
		}

		public async Task Handle(OrderDeclinedFailed message, IMessageHandlerContext context)
		{
			await context.Publish(new LogItem(nameof(Data.Aggregator), message.OrderId, null, OrderStatus.DeclineFailed));
			await context.Send(new OrderCompleted() { OrderId = message.OrderId });
		}

		public async Task Handle(OrderCompleted message, IMessageHandlerContext context)
		{
			await context.Publish(new LogItem(nameof(Data.Aggregator), message.OrderId, null, OrderStatus.Complete));
			MarkAsComplete();
		}

		public async Task Timeout(OrderPlaceTimeout state, IMessageHandlerContext context)
		{
			await context.Send(DeclineOrderWithAggregator((Data.OrderId, Data.StoreId), Data.Aggregator));
			MarkAsComplete();
		}

		public async Task Handle(AbortOrder message, IMessageHandlerContext context)
		{
			await context.Send(DeclineOrderWithAggregator((Data.OrderId, Data.StoreId), Data.Aggregator));
		}
	}
}
