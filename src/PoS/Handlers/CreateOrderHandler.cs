using NServiceBus;
using PoS.Contracts.Commands;
using System.Threading.Tasks;

namespace PoS.Handlers
{
    internal class CreateOrderHandler : IHandleMessages<CreateOrder>
    {
        public Task Handle(CreateOrder message, IMessageHandlerContext context)
        {
            // make call to OHEICS here and respond accordingly
            return Task.CompletedTask;
        }
    }
}
