using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;

namespace PoS.Handlers
{
	internal class CreateOrderHandler : IHandleMessages<PlaceOrder>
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

		private readonly List<string> GatewayTimeout = new List<string>
		{
			"timeout",
			"Time-out",
			"Timeout"
		};

		public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
		{
			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;

			if (retryCount > 0)
			{
				_logger.LogInformation("{orderId} attempting retry: {retryCount}", message.OrderId, retryCount);
			}

			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);

			await _service.CreateOrder(order)
				.Match(
				async (submittedOrder) =>
				{
					await context.Publish(new OrderPlaced
					{
						OrderId = message.OrderId,
						StoreId = order.StoreId,
						ConfirmationNumber = submittedOrder.Body.OrderConfirmationNumber
					});
				},
				async s =>
				{	
					if (GatewayTimeout.Any(s.Contains) && retryCount < 5)
					{
						throw new TimeoutException();
					}
					else
					{
						await context.Publish(new OrderAbandoned
						{
							OrderId = message.OrderId,
							StoreId = order.StoreId,
							Error = s
						});
					}

				}).ConfigureAwait(false);
		
			
		}
	}
}
