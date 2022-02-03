using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using NServiceBus;
using System;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Handlers
{
    public class MrDPlaceOrderHandler : IHandleMessages<MrDPlaceOrder>
    {
        public async Task Handle(MrDPlaceOrder message, IMessageHandlerContext context)
        {
            // Save order to DB for idempotency purposes
            await context.Publish(new MrDOrderReceived
            {
                OrderId = new Random(DateTime.Now.Millisecond).Next().ToString() // for testing only
            });
        }
    }
}
