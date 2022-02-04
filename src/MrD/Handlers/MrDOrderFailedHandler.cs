using MrD.Contracts.Commands;
using NServiceBus;
using System.Threading.Tasks;

namespace Mrd.Handlers
{
    internal class MrDOrderFailedHandler : IHandleMessages<MrDPlaceOrderFailed>
    {
        public Task Handle(MrDPlaceOrderFailed message, IMessageHandlerContext context)
        {
            // call failed on mrd
            return Task.CompletedTask;
        }
    }
}
