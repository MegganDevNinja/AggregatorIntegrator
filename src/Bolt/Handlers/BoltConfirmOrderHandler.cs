using Bolt.Contracts.Commands;
using Bolt.Contracts.Events;
using NServiceBus;
using System.Threading.Tasks;

namespace Bolt.Handlers
{
    public class BoltConfirmOrderHandler : IHandleMessages<BoltConfirmOrder>
    {
        public Task Handle(BoltConfirmOrder message, IMessageHandlerContext context)
        {
	        return context.Publish(new BoltOrderConfirmed() { OrderId = message.OrderId });
        }
    }
}
