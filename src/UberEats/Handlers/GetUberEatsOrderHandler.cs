using NServiceBus;
using Persistence;
using System.Threading.Tasks;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;
using UberEats.Extensions;

namespace UberEats.Handlers
{
    public class GetUberEatsOrderHandler : IHandleMessages<GetUberEatsOrder>
    {
        private readonly UberEatsService _uberEatsService;
        private readonly Repository _repository;

        public GetUberEatsOrderHandler(UberEatsService uberEatsService, Repository repository)
        {
            _uberEatsService = uberEatsService;
            _repository = repository;
        }

        public async Task Handle(GetUberEatsOrder message, IMessageHandlerContext context)
        {
            var uberEatsOrderResult = await _uberEatsService.GetOrderDetails(message.Id);

            if (uberEatsOrderResult.IsFailure)
            {
                return;
            }

            // persist order, this might have to happen earlier for idempotency, will need to investigate further
            await _repository.Update(uberEatsOrderResult.Value.AsOrder());

            await context.Publish(new UberEatsOrderRetrieved
            {
                OrderId = message.Id,
				StoreId = uberEatsOrderResult.Value.store.id
            });
        }
    }
}
