using System;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using NServiceBus;
using OrderRouting;
using Persistence;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;
using UberEats.Extensions;
using UberEats.Order;

namespace UberEats.Handlers
{
	public class RetrieveOrderHandler : IHandleMessages<RetrieveOrder>
    {
        private readonly UberService _uberEatsService;
        private readonly Repository _repository;
		private readonly OrderProcessOrchestrator _processOrchestrator;

        public RetrieveOrderHandler(UberService uberEatsService, Repository repository, OrderProcessOrchestrator processOrchestrator)
        {
            _uberEatsService = uberEatsService;
            _repository = repository;
			_processOrchestrator = processOrchestrator;
        }

        public async Task Handle(RetrieveOrder message, IMessageHandlerContext context)
        {
            await _uberEatsService.GetOrderDetails(message.Id)
				.Tap(
					async s =>
					{
						try
						{
							await _repository.Update(s.AsOrder());
							var isTsStore = await _processOrchestrator.SelectOrderProcess(s.store.merchant_store_id);
							//await process.Value.ProcessOrder(message.Id, s.store.merchant_store_id, s.display_id, context);
							await context.Publish(new UberOrderRetrieved
							{
								OrderId = message.Id,
								StoreId = s.store.merchant_store_id,
								DisplayId = s.display_id,
								IsTsStore = isTsStore.Value
							});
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
