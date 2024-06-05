using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Response;
using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Newtonsoft.Json;
using NServiceBus;
using Persistence;
using Persistence.Entities;
using UberEats.Order;
using Utilities;

namespace API.Service
{
	public class OrderValidationAndRetryService
	{
		private readonly Repository _repository;
		internal readonly IMessageSession _messageSession;
		public OrderValidationAndRetryService(Repository repository, IMessageSession messageSession)
		{
			_repository = repository;
			_messageSession = messageSession;
		}

		public async Task<Result<OrderStatusResponse>> ValidateOrder(string requestOrderId, Order order)
		{
			var status = ConvertStringToEnum(order.Status);
			return status switch
			{
				OrderStatus.Received => OrderStatusResponse.Processing(requestOrderId, OrderStatus.Received),
				OrderStatus.Retrieved => OrderStatusResponse.Processing(requestOrderId, OrderStatus.Retrieved),
				OrderStatus.SentToPoS => OrderStatusResponse.Processing(requestOrderId, OrderStatus.SentToPoS),
				OrderStatus.FailedSentToPoS => OrderStatusResponse.Failed(requestOrderId, OrderStatus.FailedSentToPoS),
				OrderStatus.Declined => OrderStatusResponse.Failed(requestOrderId, OrderStatus.Declined),
				OrderStatus.DeclineFailed => OrderStatusResponse.Failed(requestOrderId, OrderStatus.DeclineFailed),
				OrderStatus.Confirmed => OrderStatusResponse.Completed(requestOrderId, OrderStatus.Confirmed),
				OrderStatus.ConfirmationFailed => OrderStatusResponse.Completed(requestOrderId, OrderStatus.ConfirmationFailed),
				OrderStatus.Complete => OrderStatusResponse.Completed(requestOrderId, OrderStatus.Complete),
				OrderStatus.TimedOut => OrderStatusResponse.Failed(requestOrderId, OrderStatus.TimedOut),
				OrderStatus.Failure => OrderStatusResponse.Failed(requestOrderId, OrderStatus.Failure),
				OrderStatus.PreparingOrder => OrderStatusResponse.Processing(requestOrderId, OrderStatus.PreparingOrder),
				OrderStatus.PlacingOrder => OrderStatusResponse.Processing(requestOrderId, OrderStatus.PlacingOrder),
			};
		}

		//[TODO]: Initial POC implementation. Will be relooked at later on when things have gotten less hectic
		// Decision was made for now to rather remove item from queue instead of allowing for a retry
		public async Task<Result> RetryKioskOrder(KioskOrderRequest retryRequest)
		{
			try
			{
				var rowKey = KioskSystemUniqueId.KioskUniqueId(retryRequest.OrderId, retryRequest.StoreId);
				var originalOrder = await _repository.Get(rowKey);
				var originalOrderState = await ValidateOrder(rowKey, originalOrder);
				if(originalOrderState.Value.SystemStatus != SystemStatus.Failed.ToString())
				{
					return Result.Success($"Original Order is currently in {originalOrderState.Value.SystemStatus} and cannot be retried at this point.");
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

				var auditRecord = await _repository.Get<OrderRetryAudit>();

				if (auditRecord.Value is null)
				{
					await _repository.Add(audit);
				}
				else
				{
					await _repository.Update(audit);
				}

				return Result.Success($"Retry Order {retryRequest.OrderId} successfully received and queued");
			}
			catch (Exception ex)
			{
				return Result.Failure($"Failed to inject Retry Order: {retryRequest.Id}. Exception: {ex.Message}");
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
