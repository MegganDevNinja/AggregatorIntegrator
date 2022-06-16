using CSharpFunctionalExtensions;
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
            await _uberEatsService.GetOrderDetails(message.Id)
				.Tap(
					async s =>
					{
						await _repository.Update(s.AsOrder());

						await context.Publish(new UberEatsOrderRetrieved
						{
							OrderId = message.Id,
							StoreId = s.store.id
						});
					})
				.OnFailure(
					async () =>
					{
						await context.Publish(new UberEatsOrderNotRetrieved
						{
							OrderId = message.Id,
						});
					});
        }
    }
}
