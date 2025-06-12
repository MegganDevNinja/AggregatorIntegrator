using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Events;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using NServiceBus;
using OrderRouting;
using Persistence;
using PoS.Contracts.Commands;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;
using UberEats.Extensions;

namespace UberEats.Handlers
{
	public class RetrieveOrderHandler : IHandleMessages<RetrieveOrder>
    {
        private readonly UberService _uberEatsService;
        private readonly Repository _repository;
		private readonly OrderProcessOrchestrator _processOrchestrator;
		private readonly Settings _settings;
		private readonly ILogger _logger;

        public RetrieveOrderHandler(UberService uberEatsService, Repository repository, OrderProcessOrchestrator processOrchestrator, IOptions<Settings> settings, ILogger<RetrieveOrderHandler> logger)
        {
            _uberEatsService = uberEatsService;
            _repository = repository;
			_processOrchestrator = processOrchestrator;
			_settings = settings.Value;
			_logger = logger;
        }

        public async Task Handle(RetrieveOrder message, IMessageHandlerContext context)
        {
            await _uberEatsService.GetOrderDetails(message.Id)
				.Tap(
					async s =>
					{
						try
						{
							Result<bool> isTsStore = false;
							if (!_settings.TSApiSettings.IgnoreTSFlag)
							{
								isTsStore = await _processOrchestrator.SelectOrderProcess(s.store.merchant_store_id);
							}

							var order = s.AsOrder(isTsStore.Value);
							
							await _repository.Update(order);
							_logger.LogTrace($"Successfully updated order {message.Id} in Uber RetrieveOrderHandler. . .");

							if (isTsStore.Value)
							{
								await context.Publish(new AggregatorOrderPlaced
								{
									OrderId = message.Id,
									DisplayId = s.display_id,
									StoreId = s.store.merchant_store_id,
									Aggregator = OrderAggregator.UberEats,
									IsTsStore = isTsStore.Value
									
								});
							}
							else
							{
								await context.Publish(new UberOrderRetrieved
								{
									OrderId = message.Id,
									StoreId = s.store.merchant_store_id,
									DisplayId = s.display_id,
									IsTsStore = isTsStore.Value
								});
							}
						}
						catch(Exception ex)
						{
							_logger.LogError($"Error processing order {s.display_id} from Uber Eats: {ex.Message}, storeId: {s.store.merchant_store_id}");
							await context.Publish(new UberOrderRetrievalFailed
							{
								OrderId = s.display_id,
								StoreId = s.store.merchant_store_id,
								Aggregator = OrderAggregator.UberEats,
								ErrorMessage = ex.Message
							});
						}
					})
				.TapError(async 
					error =>
					{
						_logger.LogError($"Error retrieving order {message.Id} from Uber Eats: {error}");
						await context.Publish(new UberOrderRetrievalFailed
						{
							OrderId = message.Id,
							ErrorMessage = error
						});
					});
        }
    }
}
