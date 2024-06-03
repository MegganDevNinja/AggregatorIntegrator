using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Response;
using CSharpFunctionalExtensions;
using Persistence;

namespace Kiosk
{
	public class OrderValidationAndRetryService
	{
		private readonly Repository _repository;
		public OrderValidationAndRetryService(Repository repository)
		{
			_repository = repository;
		}

		public async Task<Result<OrderStatusResponse>> ValidateOrder(string requestOrderId,Order order)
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

		//public async Task<Result> RetryKioskOrder(string originalOrderId,Order retryOrder)
		//{
		//	var originalOrder = await _repository.Get(retryOrder.Id);
		//	var test = await _repository.Update(originalOrder with { Ref = status.ToString() }).ConfigureAwait(false);
		//	return;
		//}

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
