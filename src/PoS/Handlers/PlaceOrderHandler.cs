using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using NServiceBus;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using PoS.Exceptions;
using PoS.Extensions;
using PoS.OHEICS;

namespace PoS.Handlers
{
	public class PlaceOrderHandler : IHandleMessages<PlaceOrder>
	{
		private readonly OHEICSService _service;
		private readonly ILogger _logger;
		public PlaceOrderHandler(OHEICSService service, ILogger<PlaceOrderHandler> logger)
		{
			_service = service;
			_logger = logger;
		}

		private readonly List<string> _retryScenarios = new List<string>
		{
			"Time-out",
			"Timeout",
			"Unable to contact the restaurant"
		};

		public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
		{
			TelemetryContextStore.CurrentOperationId = message.OperationId;

			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;

			if (retryCount > 0)
			{
				_logger.LogInformation("{orderId} attempting retry: {retryCount}", OrderExtensions.GetOrderId(message.OrderId, message.DisplayId), retryCount);
			}

			try
			{
				await _service.PlaceOrder(message.SessionId, message.BasketTotal, OrderExtensions.GetOrderId(message.OrderId, message.DisplayId), message.PaymentOptionsId, message.Aggregator)
					.Match(
					async (submittedOrder) =>
					{
						await context.Publish(new OrderPlaced
						{
							OrderId = message.OrderId,
							StoreId = message.StoreId,
							ConfirmationNumber = submittedOrder.Body.OrderConfirmationNumber,
							DisplayId = message.DisplayId
						});
					},
					async error =>
					{
						if (ShouldRetry(error, retryCount))
						{
							throw new ForceRetryException();
						}
						else
						{
							await context.Publish(new OrderAbandoned
							{
								OrderId = message.OrderId,
								StoreId = message.StoreId,
								DisplayId = message.DisplayId,
								Error = error
							});
						}

					}).ConfigureAwait(false);
			}
			catch(Exception ex)
			{
				await context.Publish(new OrderAbandoned
				{
					OrderId = message.OrderId,
					StoreId = message.StoreId,
					DisplayId = message.DisplayId,
					Error = ex.Message
				});
			}
		}

		private bool ShouldRetry(string error, int retryCount)
		{
			return _retryScenarios.Any(x => error.Contains(x, StringComparison.OrdinalIgnoreCase)) && retryCount < 2;
		}
	}
}
