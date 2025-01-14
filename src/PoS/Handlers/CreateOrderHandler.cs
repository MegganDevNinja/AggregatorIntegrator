using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using PoS.Exceptions;
using PoS.Extensions;

namespace PoS.Handlers
{
	internal class CreateOrderHandler : IHandleMessages<PrepareOrder>
	{
		private readonly OHEICSService _service;
		private readonly Repository _repository;
		private readonly ILogger _logger;

		public CreateOrderHandler(OHEICSService service, Repository repository, ILogger<CreateOrderHandler> logger)
		{
			_service = service;
			_repository = repository;
			_logger = logger;
		}

		private readonly List<string> _retryScenarios = new List<string>
		{
			"Time-out",
			"Timeout",
			"Unable to contact the restaurant"
		};

		public async Task Handle(PrepareOrder message, IMessageHandlerContext context)
		{
			TelemetryContextStore.CurrentOperationId = System.Diagnostics.Activity.Current?.Id ?? Guid.NewGuid().ToString();
			
			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;

			if (retryCount > 0)
			{
				_logger.LogInformation("{orderId} attempting retry: {retryCount}", OrderExtensions.GetOrderId(message.OrderId, message.DisplayId), retryCount);
			}

			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);
			_logger.LogTrace($"Retrieved order {message.OrderId} for Oheics PrepareOrder {JsonConvert.SerializeObject(order)}");

			await _service.CreateOrder(order, message.StoreId, message.PaymentOption)
				.Match(
				async (submittedOrder) =>
				{
					
					await context.Publish(new OrderPrepared
					{
						OrderId = message.OrderId,
						DisplayId = message.DisplayId,
						StoreId = order.StoreId,
						SessionId = submittedOrder.sessionId,
						BasketTotal = submittedOrder.basketTotal,
						PaymentOptionsId = submittedOrder.paymentOptionsId,
						OperationId = TelemetryContextStore.CurrentOperationId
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
							StoreId = order.StoreId,
							DisplayId = message.DisplayId,
							Error = error
						});
					}

				}).ConfigureAwait(false);
		}

		private bool ShouldRetry(string error, int retryCount)
		{
			return _retryScenarios.Any(x => error.Contains(x, StringComparison.OrdinalIgnoreCase)) && retryCount < 2;
		}
	}
}
