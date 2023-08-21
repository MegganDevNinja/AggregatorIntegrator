using CSharpFunctionalExtensions;
using NServiceBus;
using Persistence;
using System.Threading.Tasks;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;
using UberEats.Extensions;

namespace UberEats.Handlers
{
    public class RetrieveOrderHandler : IHandleMessages<RetrieveOrder>
    {
        private readonly UberService _uberEatsService;
        private readonly Repository _repository;

        public RetrieveOrderHandler(UberService uberEatsService, Repository repository)
        {
            _uberEatsService = uberEatsService;
            _repository = repository;
        }

        public async Task Handle(RetrieveOrder message, IMessageHandlerContext context)
        {
			
            await _uberEatsService.GetOrderDetails(message.Id)
				.Tap(
					async s =>
					{
						await _repository.Update(s.AsOrder());
						await context.Publish(new UberOrderRetrieved
						{
							OrderId = message.Id,
							StoreId = s.store.merchant_store_id,
							DisplayId = s.display_id
						});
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
