using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using Bolt.Contracts.Commands;
using Kiosk.Contracts.Commands;
using MrD.Contracts.Commands;
using NServiceBus;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using Tracing.Contracts;
using UberEats.Contracts.Commands;

namespace AggregatorIntegrator
{
	public class OrderSaga : Saga<OrderData>,
								IAmStartedByMessages<Contracts.Commands.PlaceOrder>,
								IHandleMessages<OrderPrepared>,
								IHandleMessages<AggregatorOrderPlaced>,
								IHandleMessages<OrderPlaced>,
								IHandleMessages<OrderAbandoned>,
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
				.ToMessage<Contracts.Commands.PlaceOrder>(message => message.OrderId)
				.ToMessage<OrderPrepared>(message => message.OrderId)
				.ToMessage<OrderPlaced>(message => message.OrderId)
				.ToMessage<OrderAbandoned>(message => message.OrderId)
				.ToMessage<OrderConfirmed>(message => message.OrderId)
				.ToMessage<OrderConfirmedFailed>(message => message.OrderId)
				.ToMessage<OrderDeclined>(message => message.OrderId)
				.ToMessage<OrderDeclinedFailed>(message => message.OrderId)
				.ToMessage<AggregatorOrderPlaced>(message => message.OrderId)
				.ToMessage<OrderCompleted>(message => message.OrderId)
				.ToMessage<AbortOrder>(message => message.OrderId)
				.ToMessage<OrderTimedOut>(message => message.OrderId);
		}

		private static ICommand ConfirmOrderWithAggregator(string orderId, string displayId, string storeId, string reference, OrderAggregator aggregator) =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDConfirmOrder() { OrderId = orderId, StoreId = storeId },
				OrderAggregator.Bolt => new BoltAcceptOrder() { OrderId = orderId, StoreId = storeId },
				OrderAggregator.UberEats => new UberConfirmOrder() { OrderId = orderId, DisplayId = displayId, StoreId = storeId },
				OrderAggregator.Kiosk => new KioskConfirmOrder() { OrderId = orderId, Reference = reference, StoreId = storeId },
				_ => throw new NotImplementedException()
			};


		private ICommand DeclineOrderWithAggregator((string orderId, string storeId) detail, OrderAggregator aggregator, string reference, string displayId, string error = default!) =>
			aggregator switch
			{
				OrderAggregator.MrD => new MrDDeclineOrder() { OrderId = detail.orderId, StoreId = detail.storeId, NotificationEndpoint = Data.NotificationEndpoint, Error = error},
				OrderAggregator.UberEats => new UberDeclineOrder() { OrderId = detail.orderId, StoreId = detail.storeId, ErrorMessage = error, Aggregator = OrderAggregator.UberEats},
				OrderAggregator.Bolt => new BoltRejectOrder() { OrderId = detail.orderId, StoreId = detail.storeId},
				OrderAggregator.Kiosk => new KioskDeclineOrder() { OrderId = detail.orderId, Reference = reference, StoreId = detail.storeId},
				_ => throw new NotImplementedException("Still need to do these")
			};
		
		public async Task Handle(Contracts.Commands.PlaceOrder message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId), message, OrderStatus.Received, message.Aggregator, nameof(Contracts.Commands.PlaceOrder), context);

			TimeSpan timeInQueue = TimeSpan.Zero;

			Data.Aggregator = message.Aggregator;
			
			timeInQueue = CheckMessageTimeInQueue(context, message);

			var inQueueTooLong = message.Aggregator switch
			{
				OrderAggregator.Kiosk => timeInQueue > TimeSpan.FromSeconds(28),
				OrderAggregator.MrD or OrderAggregator.UberEats => timeInQueue > TimeSpan.FromMinutes(5),
				_ => throw new NotImplementedException()
			};

			if (inQueueTooLong)
			{
				await context.Publish(new OrderAbandoned
				{
					OrderId = message.OrderId,
					StoreId = message.StoreId,
					Error = "Order Abandoned due to message being in the queue for too long"
				});
				return;
			}

			timeInQueue = TimeSpan.FromSeconds(28) - timeInQueue;
			
			var timeout = message.Aggregator switch
			{
				OrderAggregator.Kiosk => TimeSpan.FromSeconds(timeInQueue.Seconds),
				OrderAggregator.UberEats or OrderAggregator.MrD => new TimeSpan(0, 4, 50),
				_ => throw new NotImplementedException()
			};

			await RequestTimeout<OrderTimedOut>(context, timeout);
			
			Data.StoreId = message.StoreId;
			Data.OrderId = message.OrderId;
			Data.Reference = message.Reference;
			Data.OrderPaymentOption = message.OrderPaymentOption;
			Data.NotificationEndpoint = message.NotificationEndpoint;

			await PlaceOrder(message, context);
		}

		private async Task PlaceOrder(Contracts.Commands.PlaceOrder message, IMessageHandlerContext context)
		{
			switch (message.Aggregator)
			{
				case OrderAggregator.MrD:
					if (!message.IsTsStore)
					{
						await context.Send(new MrDPlaceOrder()
						{
							OrderId = message.OrderId,
							StoreId = message.StoreId,
							NotificationEndpoint = message.NotificationEndpoint,
							IsTsStore = message.IsTsStore,
						});
					}
					else
					{
						Data.PlacingOrder = true;
						await context.Send(new TSPrepareOrder()
						{
							OrderId = message.OrderId,
							DisplayId = Data.DisplayId,
							PaymentOption = Data.OrderPaymentOption,
							Aggregator = message.Aggregator,
							NotificationEndpoint= message.NotificationEndpoint,
						});
					}
					break;
				case OrderAggregator.UberEats:
					await context.Send(new UberPlaceOrder() { OrderId = message.OrderId });
					break;
				case OrderAggregator.Bolt:
					await context.Send(() => new BoltPlaceOrder() { OrderId = message.OrderId });
					break;
				case OrderAggregator.Kiosk:
					Data.PlacingOrder = true;
					await context.Send(new TSPrepareOrder()
					{
						OrderId = message.OrderId,
						DisplayId = Data.DisplayId,
						PaymentOption = Data.OrderPaymentOption,
						Aggregator = message.Aggregator,

					});
					break;
			}
		}

		private TimeSpan CheckMessageTimeInQueue(IMessageHandlerContext context, Contracts.Commands.PlaceOrder message)
		{
			context.MessageHeaders.TryGetValue("TimeReceived", out var timeReceived);

			DateTime.TryParse(timeReceived, out var messageTimeReceived);

			return DateTime.Now - messageTimeReceived;
		}

		public async Task Handle(AggregatorOrderPlaced message, IMessageHandlerContext context)
		{
			Data.DisplayId = message.DisplayId;
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.PreparingOrder, message.Aggregator, nameof(AggregatorOrderPlaced), context);

			if (message.IsTsStore)
			{
				Data.PlacingOrder = true;
				await context.Send(new TSPrepareOrder() { OrderId = message.OrderId, DisplayId = message.DisplayId, PaymentOption = Data.OrderPaymentOption, Aggregator = message.Aggregator });
			}
			else
			{
				await context.Send(new PrepareOrder() 
				{ 
					OrderId = message.OrderId, 
					DisplayId = message.DisplayId, 
					PaymentOption = Data.OrderPaymentOption, 
					Aggregator = message.Aggregator,
					StoreId = message.StoreId
				});
			}
		
		}

		public async Task Handle(OrderPrepared message, IMessageHandlerContext context)
		{
			Data.PlacingOrder = true;
			if (!Data.HasOrderTimedOut)
			{
				await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.PlacingOrder, Data.Aggregator, nameof(OrderPrepared), context);
				await context.Send(new PoS.Contracts.Commands.PlaceOrder() 
				{ 
					OrderId = message.OrderId, 
					DisplayId = message.DisplayId,
					SessionId = message.SessionId, 
					BasketTotal = message.BasketTotal, 
					PaymentOptionsId = message.PaymentOptionsId, 
					Aggregator = Data.Aggregator, 
					StoreId = message.StoreId,  
					OperationId = message.OperationId
				});
			}
		}

		public async Task Handle(OrderPlaced message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.SentToPoS, Data.Aggregator, nameof(OrderPlaced), context);
			await context.Send(ConfirmOrderWithAggregator(
				message.OrderId,
				message.DisplayId,
				message.StoreId,
				Data.Reference,
				Data.Aggregator));
		}

		public async Task Handle(OrderAbandoned message, IMessageHandlerContext context)
		{
			await Trace(new OrderIdData(message.OrderId, message.DisplayId), message, OrderStatus.FailedSentToPoS, Data.Aggregator, nameof(OrderAbandoned), context);
			await context.Send(DeclineOrderWithAggregator((message.OrderId, message.StoreId), Data.Aggregator, Data.Reference, message.DisplayId, message.Error));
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
			if (!Data.PlacingOrder)
			{
				Data.HasOrderTimedOut = true;
				state.OrderId = Data.OrderId;
				state.Aggregator = Data.Aggregator;
				state.StoreId = Data.StoreId;

				await Trace(new OrderIdData(Data.OrderId), state, OrderStatus.TimedOut, Data.Aggregator, nameof(OrderTimedOut), context);
				await context.Send(DeclineOrderWithAggregator((Data.OrderId, Data.StoreId), Data.Aggregator, Data.Reference, Data.DisplayId, state.ErrorMessage));
			}
		}

		public async Task Handle(AbortOrder message, IMessageHandlerContext context)
		{
			await context.Send(DeclineOrderWithAggregator((message.OrderId, message.StoreId), message.Aggregator, Data.Reference, message.OrderId, message.ErrorMessage));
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
