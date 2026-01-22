using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Response;
using API.Models;
using API.Models.Extensions;
using Azure;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using Newtonsoft.Json;
using NServiceBus;
using Persistence;
using Persistence.Entities;
using PoS.Handlers;
using UberEats.Order;
using Utilities;

namespace API.Service
{
	public class OrderValidationAndRetryService
	{
		private readonly Repository _repository;
		internal readonly IMessageSession _messageSession;
		private readonly ILogger _logger;
		public OrderValidationAndRetryService(ILogger<OrderValidationAndRetryService> logger, Repository repository, IMessageSession messageSession)
		{
			_logger = logger;
			_repository = repository;
			_messageSession = messageSession;
		}

		public async Task<Result<OrderStatusResponse>> ValidateOrder(string requestOrderId, Order order)
		{
			var status = ConvertStringToEnum(order.Status);
			return status switch
			{
				OrderStatus.Received => OrderStatusResponse.Processing(requestOrderId, order.Reference, OrderStatus.Received),
				OrderStatus.Retrieved => OrderStatusResponse.Processing(requestOrderId, order.Reference, OrderStatus.Retrieved),
				OrderStatus.SentToPoS => OrderStatusResponse.Processing(requestOrderId, order.Reference, OrderStatus.SentToPoS),
				OrderStatus.FailedSentToPoS => OrderStatusResponse.Failed(requestOrderId, order.Reference, OrderStatus.FailedSentToPoS),
				OrderStatus.Declined => OrderStatusResponse.Failed(requestOrderId, order.Reference, OrderStatus.Declined),
				OrderStatus.DeclineFailed => OrderStatusResponse.Failed(requestOrderId, order.Reference, OrderStatus.DeclineFailed),
				OrderStatus.Confirmed => OrderStatusResponse.Completed(requestOrderId, order.Reference, OrderStatus.Confirmed),
				OrderStatus.ConfirmationFailed => OrderStatusResponse.Completed(requestOrderId, order.Reference, OrderStatus.ConfirmationFailed),
				OrderStatus.Complete => OrderStatusResponse.Completed(requestOrderId, order.Reference, OrderStatus.Complete),
				OrderStatus.TimedOut => OrderStatusResponse.Failed(requestOrderId, order.Reference, OrderStatus.TimedOut),
				OrderStatus.Failure => OrderStatusResponse.Failed(requestOrderId, order.Reference, OrderStatus.Failure),
				OrderStatus.PreparingOrder => OrderStatusResponse.Processing(requestOrderId, order.Reference, OrderStatus.PreparingOrder),
				OrderStatus.PlacingOrder => OrderStatusResponse.Processing(requestOrderId, order.Reference, OrderStatus.PlacingOrder),
			};
		}

		private OrderStatus ConvertStringToEnum(string status)
		{
			OrderStatus result;
			if (Enum.TryParse(status, true, out result))
			{
				return result;
			}

			throw new ArgumentException($"Invalid value for enum {typeof(OrderStatus).Name}: {status}");
		}
	}
}
