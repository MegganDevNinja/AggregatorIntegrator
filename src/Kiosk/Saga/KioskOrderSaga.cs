using AggregatorIntegrator.Contracts;
using Kiosk.Contracts.Commands;
using Kiosk.Contracts.Events;
using NServiceBus;

namespace Kiosk.Saga
{
	public class KioskOrderSaga : Saga<KioskData>,
								IAmStartedByMessages<KioskPlaceOrder>,
								IAmStartedByMessages<KioskOrderConfirmed>,
								IHandleMessages<KioskConfirmOrder>,
								IHandleMessages<KioskOrderConfirmedFailed>,
								IHandleMessages<KioskDeclineOrder>,
								IHandleMessages<KioskOrderDeclined>,
								IHandleMessages<KioskOrderDeclinedFailed>
	{
		protected override void ConfigureHowToFindSaga(SagaPropertyMapper<KioskData> mapper)
		{
			mapper.MapSaga(saga => saga.OrderId)
				.ToMessage<KioskPlaceOrder>(message => message.OrderId)
				.ToMessage<KioskConfirmOrder>(message => message.OrderId)
				.ToMessage<KioskOrderConfirmed>(message => message.OrderId)
				.ToMessage<KioskOrderConfirmedFailed>(message => message.OrderId)
				.ToMessage<KioskDeclineOrder>(message => message.OrderId)
				.ToMessage<KioskOrderDeclined>(message => message.OrderId)
				.ToMessage<KioskOrderDeclinedFailed>(message => message.OrderId);
		}

		public async Task Handle(KioskPlaceOrder message, IMessageHandlerContext context)
		{
			Data.OrderId = message.OrderId;
			await context.Publish(new AggregatorIntegrator.Contracts.Events.AggregatorOrderPlaced() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = OrderAggregator.Kiosk, IsTsStore = message.IsTsStore });
		}

		public async Task Handle(KioskConfirmOrder message, IMessageHandlerContext context)
		{
			await context.SendLocal(new ConfirmOrder { OrderId = message.OrderId, Reference = message.Reference, StoreId = message.StoreId });
		}

		public async Task Handle(KioskOrderConfirmed message, IMessageHandlerContext context)
		{
				await context.Publish(new AggregatorIntegrator.Contracts.Events.OrderConfirmed()
				{
					OrderId = message.OrderId,
					StoreId = message.StoreId,
					Aggregator = OrderAggregator.Kiosk
				});
				MarkAsComplete();
		}

		public async Task Handle(KioskOrderConfirmedFailed message, IMessageHandlerContext context)
		{
			await context.Publish(new AggregatorIntegrator.Contracts.Events.OrderConfirmedFailed() { OrderId = message.OrderId, Aggregator = OrderAggregator.Kiosk, Error = message.Error });
			MarkAsComplete();
		}

		public async Task Handle(KioskDeclineOrder message, IMessageHandlerContext context)
		{
			await context.SendLocal(new DeclineOrder()
			{
				OrderId = message.OrderId,
				Reference = message.Reference,
				StoreId = message.StoreId
			});
		}

		public async Task Handle(KioskOrderDeclined message, IMessageHandlerContext context)
		{
			await context.Publish(new AggregatorIntegrator.Contracts.Events.OrderDeclined() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = OrderAggregator.Kiosk });
			MarkAsComplete();
		}

		public async Task Handle(KioskOrderDeclinedFailed message, IMessageHandlerContext context)
		{
			await context.Publish(new AggregatorIntegrator.Contracts.Events.OrderDeclinedFailed() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = OrderAggregator.Kiosk });
			MarkAsComplete();
		}
	}
}
