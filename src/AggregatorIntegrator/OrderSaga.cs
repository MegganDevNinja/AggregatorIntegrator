using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using Bolt.Contracts.Commands;
using Common;
using Monitoring.Contracts;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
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

		private static ICommand NotifyAggregatorOrderPlaced(string orderId, OrderAggregator aggregator) => aggregator switch
		{
			//OrderAggregator.MrD => new MrDOrderPlaced() { OrderId = orderId },
			//OrderAggregator.Bolt => new BoltPlaceOrder() { OrderId = orderId },
			//OrderAggregator.UberEats => new UberPlaceOrder() { OrderId = orderId },
			_ => throw new NotImplementedException()
		};

		private static ICommand ConfirmOrderWithAggregator(string orderId, string storeId, OrderAggregator aggregator) =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDConfirmOrder() { OrderId = orderId, StoreId = storeId },
				OrderAggregator.Bolt => new BoltAcceptOrder() { OrderId = orderId, StoreId = storeId },
				OrderAggregator.UberEats => new UberConfirmOrder() { OrderId = orderId, StoreId = storeId },
				_ => throw new NotImplementedException()
			};

		private static ICommand DeclineOrderWithAggregator((string orderId, string storeId) detail, OrderAggregator aggregator) =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDDeclineOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				OrderAggregator.UberEats => new UberDeclineOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				OrderAggregator.Bolt => new BoltRejectOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				_ => throw new NotImplementedException("Still need to do these")
			};
		
		public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
		{
			await RequestTimeout<OrderTimedOut>(context, TimeSpan.FromMinutes(10));

			Data.Aggregator = message.Aggregator;
			Data.StoreId = message.StoreId;
			await context.Send( () => new MrDOrderPlaced() { OrderId = message.OrderId });
			//await context.Publish( NotifyAggregatorOrderPlaced(message.OrderId, message.Aggregator));
		}

		public Task Handle(OrderPlaced message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return Task.CompletedTask;
			//return context.SendLocal(new PoS.Contracts.Commands.PlaceOrder() { OrderId = message.OrderId});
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
			await context.Publish(new OrderCompleted() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = Data.Aggregator });
		}

		public Task Handle(OrderConfirmedFailed message, IMessageHandlerContext context)
		{
			Trace(OrderStatus.DeclineFailed);
			MarkAsComplete();
			return Task.CompletedTask;
		}

		public Task Handle(OrderDeclined message, IMessageHandlerContext context)
		{
			Trace(OrderStatus.Declined);
			MarkAsComplete();
			return Task.CompletedTask;
		}

		private Task Trace()
		{
			await context.Publish(new OrderStatusChanged(message.OrderId, OrderStatus.Declined, message.));
			await context.Publish(new LogItem(()));
		}

		public Task Handle(OrderDeclinedFailed message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return Task.CompletedTask;
		}

		public async Task Timeout(OrderTimedOut state, IMessageHandlerContext context)
		{
			await context.Send(DeclineOrderWithAggregator((Data.OrderId, Data.StoreId), Data.Aggregator));
		}

		public async Task Handle(AbortOrder message, IMessageHandlerContext context)
		{
			await context.Send(DeclineOrderWithAggregator((Data.OrderId, Data.StoreId), Data.Aggregator));
		}

		public Task Handle(OrderCompleted message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return Task.CompletedTask;
		}
	}
}
