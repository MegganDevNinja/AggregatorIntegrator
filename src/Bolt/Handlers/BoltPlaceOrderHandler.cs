using Bolt.Contracts.Commands;
using Bolt.Contracts.Events;
using NServiceBus;
using System;
using System.Threading.Tasks;

namespace Bolt.Handlers
{
    internal class BoltPlaceOrderHandler : IHandleMessages<BoltPlaceOrder>
    {
        public async Task Handle(BoltPlaceOrder message, IMessageHandlerContext context)
        {
            await context.Publish(new BoltOrderReceived
            {
                OrderId = new Random(DateTime.Now.Millisecond).Next().ToString() // for testing only
            });
        }
    }
}
