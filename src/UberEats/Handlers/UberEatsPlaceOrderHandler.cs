using NServiceBus;
using System;
using System.Threading.Tasks;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

namespace UberEats.Handlers
{
    public class UberEatsPlaceOrderHandler : IHandleMessages<UberEatsPlaceOrder>
    {
        public async Task Handle(UberEatsPlaceOrder message, IMessageHandlerContext context)
        {
            // Save order to DB for idempotency purposes
            await context.Publish(new UberEatsOrderReceived
            {
                OrderId = new Random(DateTime.Now.Millisecond).Next().ToString() // for testing only
            });
        }
    }
}
