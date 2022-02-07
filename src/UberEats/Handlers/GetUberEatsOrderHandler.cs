using NServiceBus;
using System.Threading.Tasks;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

namespace UberEats.Handlers
{
    public class GetUberEatsOrderHandler : IHandleMessages<GetUberEatsOrder>
    {
        private readonly UberEatsService _uberEatsService;

        public GetUberEatsOrderHandler(UberEatsService uberEatsService)
        {
            _uberEatsService = uberEatsService;
        }

        public async Task Handle(GetUberEatsOrder message, IMessageHandlerContext context)
        {
            var uberEatsOrderResult = await _uberEatsService.GetOrderDetails(message.Id);

            if (uberEatsOrderResult.IsFailure)
            {
                return;
            }

            await context.Publish(new UberEatsOrderRetrieved
            {
                OrderId = message.Id
            });
        }
    }
}
