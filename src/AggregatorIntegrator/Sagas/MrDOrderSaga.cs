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

								IHandleMessages<MrDOrderConfirmed>,
								IHandleMessages<MrDOrderDeclined>


	{
		protected override void ConfigureHowToFindSaga(SagaPropertyMapper<MrDData> mapper)
		{
			mapper.MapSaga(saga => saga.OrderId)
				.ToMessage<MrDPlaceOrder>(message => message.OrderId)
				.ToMessage<MrDConfirmOrder>(message => message.OrderId)
				.ToMessage<MrDOrderConfirmed>(message => message.OrderId)
				.ToMessage<MrDOrderDeclined>(message => message.OrderId);

		}
		public Task Handle(MrDPlaceOrder message, IMessageHandlerContext context)
		{
			return context.Publish(new Aggregator.OrderPlaced(){ OrderId = message.OrderId});
		}

		public Task Handle(MrDOrderConfirmed message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return context.Publish(new OrderCompleted());
		}

		public Task Handle(MrDOrderDeclined message, IMessageHandlerContext context)
		{
			MarkAsComplete();
			return context.Publish(new OrderCompleted());
		}

		public Task Handle(MrDConfirmOrder message, IMessageHandlerContext context)
		{
			return context.Send(new ConfirmOrder() { OrderId = message.OrderId, StoreId = message.StoreId});
		}
	}
}
