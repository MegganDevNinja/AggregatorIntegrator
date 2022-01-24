using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using NServiceBus;
using System;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Handlers
{
    public class PlaceOrderHandler : IHandleMessages<PlaceOrder>
    {
        public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
        {
            // Save order to DB for idempotency purposes
            await context.Publish(new OrderReceived
            {
                OrderId = new Random(DateTime.Now.Millisecond).Next().ToString() // for testing only
            });
        }
    }
}
