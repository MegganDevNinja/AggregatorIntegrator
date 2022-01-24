using NServiceBus;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using System.Threading.Tasks;

namespace PoS.Handlers
{
    internal class CreateOrderHandler : IHandleMessages<CreateOrder>
    {
        private readonly OHEICSService _service;

        public CreateOrderHandler(OHEICSService service)
        {
            _service = service;
        }

        public async Task Handle(CreateOrder message, IMessageHandlerContext context)
        {
            // make call to OHEICS here and respond accordingly
            var res = await _service.CreateOrder();

            if (res.IsFailure)
            {
                await context.Publish(new OrderFailed
                {
                    OrderId = message.OrderId
                });
                return;
            }

            await context.Publish(new OrderCreated
            {
                OrderId = message.OrderId
            });
        }
    }
}
