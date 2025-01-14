using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using PoS.Exceptions;
using PoS.Extensions;
using PoS.Orders;

namespace PoS.Handlers
{
	public class PlaceOrderHandler : IHandleMessages<PlaceOrder>
	{
		private readonly OHEICSService _service;
		private readonly ILogger _logger;
		private readonly Repository _repository;
		public PlaceOrderHandler(OHEICSService service, ILogger<PlaceOrderHandler> logger, Repository repository)
		{
			_service = service;
			_logger = logger;
			_repository = repository;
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

			var orderData = new OrderData();

			if (retryCount > 0)
			{
				_logger.LogInformation("{orderId} attempting retry: {retryCount}", OrderExtensions.GetOrderId(message.OrderId, message.DisplayId), retryCount);

				orderData = await SetupOrder(message, orderData, context, retryCount).ConfigureAwait(false);

				if(retryCount < 2 && orderData.IsEmpty())
					throw new ForceRetryException();
				
				if(retryCount == 2 && orderData.IsEmpty())
					return;
			}
			else
			{
				orderData = PopulateOrderData(message.SessionId, message.BasketTotal, message.OrderId, message.DisplayId, message.PaymentOptionsId, message.Aggregator);
			}
			
			await _service.PlaceOrder(orderData.SessionId, orderData.BasketTotal, OrderExtensions.GetOrderId(orderData.OrderId, orderData.DisplayId), orderData.PaymentOptionsId, orderData.Aggregator)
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

		private async Task<OrderData> SetupOrder(PlaceOrder message, OrderData orderData, IMessageHandlerContext context, int retryCount)
		{
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);
			_logger.LogTrace($"Retrieved order {message.OrderId} for Oheics SetupOrder: {JsonConvert.SerializeObject(order)}");

			await _service.CreateOrder(order, message.StoreId)
				.Match(
				submittedOrder => {
					orderData = PopulateOrderData(submittedOrder.sessionId, submittedOrder.basketTotal, message.OrderId, message.DisplayId, message.PaymentOptionsId, message.Aggregator);
				},
				async error =>
				{
					if (retryCount == 2)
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
			return orderData;
		}

		private OrderData PopulateOrderData(string sessionId, float basketTotal, string orderId, string displayId, int paymentOptionsId, OrderAggregator aggregator)
		{
			return new OrderData
			{
				SessionId = sessionId,
				BasketTotal = basketTotal,
				OrderId = orderId,
				DisplayId = displayId,
				PaymentOptionsId = paymentOptionsId,
				Aggregator = aggregator
			};
		}

		private bool ShouldRetry(string error, int retryCount)
		{
			return _retryScenarios.Any(x => error.Contains(x, StringComparison.OrdinalIgnoreCase)) && retryCount < 2;
		}
	}
}
