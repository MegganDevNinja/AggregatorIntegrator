using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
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

		public async Task<Result<string>> ValidateOrder(Order order)
		{
			var status = ConvertStringToEnum(order.Status);

			return status switch
			{
				OrderStatus.Received => FormatProcessingStatusMessage(OrderStatus.Received),
				OrderStatus.Retrieved => FormatProcessingStatusMessage(OrderStatus.Retrieved),
				OrderStatus.SentToPoS => FormatProcessingStatusMessage(OrderStatus.SentToPoS),
				OrderStatus.FailedSentToPoS => FormatFailedStatusMessage(OrderStatus.FailedSentToPoS),
				OrderStatus.Declined => FormatFailedStatusMessage(OrderStatus.Declined),
				OrderStatus.DeclineFailed => FormatFailedStatusMessage(OrderStatus.DeclineFailed),
				OrderStatus.Confirmed => FormatProcessingStatusMessage(OrderStatus.Confirmed),
				OrderStatus.ConfirmationFailed => FormatFailedStatusMessage(OrderStatus.ConfirmationFailed),
				OrderStatus.Complete => FormatCompleteStatusMessage(OrderStatus.Complete),
				OrderStatus.TimedOut => FormatFailedStatusMessage(OrderStatus.TimedOut),
				OrderStatus.Failure => FormatFailedStatusMessage(OrderStatus.Failure),
				OrderStatus.PreparingOrder => FormatProcessingStatusMessage(OrderStatus.PreparingOrder),
				OrderStatus.PlacingOrder => FormatProcessingStatusMessage(OrderStatus.PlacingOrder),
			};
		}

		string FormatProcessingStatusMessage(OrderStatus status) => $"Processing : Order in {status} Status";
		string FormatFailedStatusMessage(OrderStatus status) => $"Failed : Order in {status} Status";
		string FormatCompleteStatusMessage(OrderStatus status) => $"Complete : Order in {status} Status";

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
