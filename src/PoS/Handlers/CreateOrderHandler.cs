using NServiceBus;
using PoS.Contracts.Commands;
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
            await _service.CreateOrder();
        }
    }
}
