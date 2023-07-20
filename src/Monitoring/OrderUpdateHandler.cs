using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Events;
using AggregatorIntegrator.Contracts;
using NServiceBus;
using Persistence;
using Pos = PoS.Contracts.Events;
using UberEats.Contracts.Events;

namespace AggregatorIntegrator.Handlers
{
	internal class OrderUpdateHandler  
		//IHandleMessages<OrderCompleted>,
		//IHandleMessages<OrderPlaced>,
		//IHandleMessages<Pos.OrderPlaced>,
		//IHandleMessages<Pos.OrderAbandoned>,
		//IHandleMessages<OrderConfirmed>,
		//IHandleMessages<OrderConfirmedFailed>,
		//IHandleMessages<OrderDeclined>,
		//IHandleMessages<OrderDeclinedFailed>,
		//IHandleMessages<OrderTimedOut>,
		//IHandleMessages<UberOrderReceived>,
		//IHandleMessages<UberOrderRetrievalFailed>

	{
		private readonly Repository _repository;

		public OrderUpdateHandler(Repository repository)
		{
			_repository = repository;
		}

		private async Task UpdateOrderStatus(string orderId, OrderStatus status)
		{
			var order = await _repository.Get(orderId).ConfigureAwait(false);
			await _repository.Update(order with { Status = status.ToString()}).ConfigureAwait(false);	
		}

		public async Task Handle(OrderCompleted message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, OrderStatus.Complete);
		}

		public async Task Handle(Pos.OrderPlaced message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, OrderStatus.SentToPoS);
		}

		public async Task Handle(OrderDeclined message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, OrderStatus.Declined);
		}

		public async Task Handle(OrderConfirmed message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, OrderStatus.Confirmed);
		}

		public async Task Handle(OrderConfirmedFailed message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, OrderStatus.ConfirmationFailed);
		}

		public async Task Handle(OrderPlaced message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, OrderStatus.Received);
		}

		public async Task Handle(Pos.OrderAbandoned message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, OrderStatus.FailedSentToPoS);
		}

		public async Task Handle(OrderTimedOut message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, OrderStatus.TimedOut);
		}

		//public async Task Handle(UberOrderReceived message, IMessageHandlerContext context)
		//{
		//	await UpdateOrderStatus(message.OrderId, OrderStatus.Retrieved);
		//}

		//public async Task Handle(UberOrderRetrievalFailed message, IMessageHandlerContext context)
		//{
		//	await UpdateOrderStatus(message.OrderId, OrderStatus.NotRetrieved);
		//}

		public async Task Handle(OrderDeclinedFailed message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, OrderStatus.DeclineFailed);
		}
	}
}
