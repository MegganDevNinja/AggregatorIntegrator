using Blue.Contracts.Commands;
using Blue.Contracts.Events;
using NServiceBus;
using System;
using System.Threading.Tasks;

namespace Blue.Handlers
{
    public class PlaceOrderHandler : IHandleMessages<PlaceOrder>
    {
        public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
        {
            await context.Publish(new OrderReceived
            {
                OrderId = new Random(DateTime.Now.Millisecond).Next().ToString() // for testing only
            });
        }
    }
}
