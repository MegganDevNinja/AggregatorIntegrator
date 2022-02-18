using MrD.Contracts.Commands;
using NServiceBus.Testing;
using PoS.Contracts.Events;
using System;
using System.Threading.Tasks;
using Xunit;

namespace AggregatorIntegrator.Tests
{
    public class OrderSagaTests
    {
        [Fact]
        public async Task OrderFailedShouldRaiseSpecificEvent()
        {
            var saga = new OrderSaga { Data = new OrderData { Aggregator = Contracts.OrderAggregator.MrD } };
            var context = new TestableMessageHandlerContext();
            var orderFailed = new OrderFailed { OrderId = Guid.NewGuid().ToString() };
            await saga.Handle(orderFailed, context).ConfigureAwait(false);

            Assert.IsType<MrDPlaceOrderFailed>(context.PublishedMessages[0].Message);
        }
    }
}
