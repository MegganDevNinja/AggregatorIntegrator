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

		public async Task<Result> RetryKioskOrder(KioskOrderRequest retryRequest)
		{
			try
			{
				var rowKey = KioskSystemUniqueId.KioskUniqueId(retryRequest.OrderId, retryRequest.SessionId);
				var originalOrder = await _repository.Get(rowKey);

				if (originalOrder is null)
				{
					_logger.LogTrace($"Original Order: {retryRequest.OrderId} SessionId: {retryRequest.SessionId} for Store {retryRequest.StoreId} does not exist");
					return Result.Failure($"Original Order: {retryRequest.OrderId} SessionId: {retryRequest.SessionId} does not exist.");
				}

				var originalOrderState = await ValidateOrder(rowKey, originalOrder);
				if (originalOrderState.Value.SystemStatus != SystemStatus.Failed.ToString())
				{
					_logger.LogTrace($"Original Order: {retryRequest.OrderId} SessionId: {retryRequest.SessionId} is currently in {originalOrderState.Value.SystemStatus} and cannot be retried at this point.");
					return Result.Failure($"Original Order is currently {originalOrderState.Value.SystemStatus} and cannot be retried at this point.");
				}
				var retryOrder = retryRequest.UpdateOrder(rowKey);
				await _repository.Update(retryOrder.Value);
				//Inject IMessageSession
				await _messageSession.Send(new PlaceOrder()
				{
					OrderId = rowKey,
					StoreId = retryRequest.StoreId,
					Reference = retryRequest.Reference,
					Aggregator = OrderAggregator.Kiosk,
					OrderPaymentOption = retryRequest.OrderPaymentOption,
					IsTsStore = true
				});
				//Audit Changes between original and retry

				var audit = new OrderRetryAudit
				{
					OriginalOrder = JsonConvert.SerializeObject(originalOrder),
					RetryOrder = JsonConvert.SerializeObject(retryOrder.Value),
					PartitionKey = "Audit",
					RowKey = rowKey
				};

				Task.Run(async () =>
				{

					var auditRecord = await _repository.Get<OrderRetryAudit>(rowKey);

					if (auditRecord.IsFailure)
					{
						await _repository.Add(audit);
					}
					else
					{
						await _repository.Update(audit);
					}
				});

				return Result.Success();
			}
			catch (Exception ex)
			{
				_logger.LogTrace($"Failed injecting Retry Order: {retryRequest.OrderId}, SessionId:{retryRequest.SessionId} for Store: {retryRequest.StoreId}. Aggregator: {retryRequest.Aggregator} with error: {ex.Message}");
				return Result.Failure($"Failed to inject Retry Order: {retryRequest.Id}");
			}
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
