using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using NServiceBus;
using System;
using System.Threading.Tasks;

namespace AggregatorIntegrator.Handlers
{
    internal class UberEatsPlaceOrderHandler : IHandleMessages<UberEatsPlaceOrder>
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
