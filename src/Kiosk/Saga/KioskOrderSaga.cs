using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using MrD.Contracts.Commands;
//using MrD.Contracts.Events;
using NServiceBus;

namespace MrD.Saga
{
	public class KioskOrderSaga : Saga<KioskData>,
								IAmStartedByMessages<KioskPlaceOrder>

								//IHandleMessages<MrDConfirmOrder>,
								//IHandleMessages<MrDDeclineOrder>,

								//IHandleMessages<MrDOrderConfirmed>,
								//IHandleMessages<MrDOrderConfirmedFailed>,

								//IHandleMessages<MrDOrderDeclined>,
								//IHandleMessages<MrDOrderDeclinedFailed>
	{
		protected override void ConfigureHowToFindSaga(SagaPropertyMapper<KioskData> mapper)
		{
			mapper.MapSaga(saga => saga.OrderId)
				.ToMessage<KioskPlaceOrder>(message => message.OrderId);
				//.ToMessage<MrDConfirmOrder>(message => message.OrderId)
				//.ToMessage<MrDDeclineOrder>(message => message.OrderId)
				//.ToMessage<MrDOrderConfirmed>(message => message.OrderId)
				//.ToMessage<MrDOrderConfirmedFailed>(message => message.OrderId)
				//.ToMessage<MrDOrderDeclined>(message => message.OrderId)
				//.ToMessage<MrDOrderDeclinedFailed>(message => message.OrderId);
		}

		public async Task Handle(KioskPlaceOrder message, IMessageHandlerContext context)
		{
			Data.OrderId = message.OrderId;
			Data.NotificationEndpoint = message.NotificationEndpoint;
			await context.Publish(new AggregatorIntegrator.Contracts.Events.AggregatorOrderPlaced() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = OrderAggregator.Kiosk });
		}
		//public async Task Handle(MrDConfirmOrder message, IMessageHandlerContext context)
		//{
		//	await context.SendLocal(new ConfirmOrder()
		//	{
		//		OrderId = message.OrderId,
		//		NotificationEndpoint = Data.NotificationEndpoint,
		//		StoreId = message.StoreId
		//	});
		//}
		//public async Task Handle(MrDDeclineOrder message, IMessageHandlerContext context)
		//{
		//	await context.SendLocal(new DeclineOrder()
		//	{
		//		OrderId = message.OrderId,
		//		StoreId= message.StoreId,
		//		NotificationEndpoint = Data.NotificationEndpoint
		//	});
		//}

		//public async Task Handle(MrDOrderConfirmed message, IMessageHandlerContext context)
		//{
		//	await context.Publish(new AggregatorIntegrator.Contracts.Events.OrderConfirmed()
		//	{
		//		OrderId = message.OrderId,
		//		StoreId = message.StoreId,
		//		Aggregator = OrderAggregator.MrD
		//	});
		//	MarkAsComplete();
		//}

		//public async Task Handle(MrDOrderConfirmedFailed message, IMessageHandlerContext context)
		//{
		//	await context.Publish(new AggregatorIntegrator.Contracts.Events.OrderConfirmedFailed() { OrderId = message.OrderId, Aggregator = OrderAggregator.MrD });
		//	MarkAsComplete();
		//}

		//public async Task Handle(MrDOrderDeclined message, IMessageHandlerContext context)
		//{
		//	await context.Publish(new AggregatorIntegrator.Contracts.Events.OrderDeclined() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = OrderAggregator.MrD });
		//	MarkAsComplete();
		//}

		//public async Task Handle(MrDOrderDeclinedFailed message, IMessageHandlerContext context)
		//{
		//	await context.Publish(new AggregatorIntegrator.Contracts.Events.OrderDeclinedFailed() { OrderId = message.OrderId, StoreId = message.StoreId, Aggregator = OrderAggregator.MrD });
		//	MarkAsComplete();
		//}
	}
}
