using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Options;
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

        public RetrieveOrderHandler(UberService uberEatsService, Repository repository, OrderProcessOrchestrator processOrchestrator, IOptions<Settings> settings)
        {
            _uberEatsService = uberEatsService;
            _repository = repository;
			_processOrchestrator = processOrchestrator;
			_settings = settings.Value;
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

							await _repository.Update(s.AsOrder(isTsStore.Value));
							
							if(isTsStore.Value)
							{
								await context.Send(new TSPrepareOrder
								{
									OrderId = message.Id,
									DisplayId = s.display_id,
									PaymentOption = OrderPaymentOption.Card,
									Aggregator = OrderAggregator.UberEats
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
							await context.Publish(new UberOrderRetrievalFailed
							{
								OrderId = message.Id
							});
						}
					})
				.TapError(
					async () =>
					{
						await context.Publish(new UberOrderRetrievalFailed
						{
							OrderId = message.Id
						});
					});
        }
    }
}
