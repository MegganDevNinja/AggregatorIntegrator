using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NServiceBus;
using Persistence;
using Tracing.Contracts;

namespace Tracing
{
	internal class OrderUpdateHandler : IHandleMessages<OrderStatusChanged>
	{
		private readonly Repository _repository;
		private readonly ILogger _logger;

		public OrderUpdateHandler(Repository repository, ILogger<OrderUpdateHandler> logger)
		{
			_repository = repository;
			_logger = logger;
		}

		private async Task UpdateOrderStatus(string orderId, OrderStatus status)
		{
			var order = await _repository.Get(orderId).ConfigureAwait(false);
			_logger.LogTrace($"Retrieved order for {orderId} in OrderUpdateHandler: {JsonConvert.SerializeObject(order)}");
			await _repository.UpdateFieldAsync(orderId, "Status", status.ToString()).ConfigureAwait(false);	
		}

		public async Task Handle(OrderStatusChanged message, IMessageHandlerContext context)
		{
			await UpdateOrderStatus(message.OrderId, message.OrderStatus);
		}
	}
}
