using NServiceBus.Testing;
using PoS.Contracts.Events;
using System;
using System.Threading.Tasks;
using MrD.Contracts.Events;
using Xunit;

namespace AggregatorIntegrator.Tests
{
    public class OrderSagaTests
    {
	   
        public async Task OrderFailedShouldRaiseSpecificEvent()
        {
            //var saga = new OrderSaga { Data = new OrderData { Aggregator = Contracts.OrderAggregator.MrD } };
            //var context = new TestableMessageHandlerContext();
            //var orderFailed = new OrderFailed { OrderId = Guid.NewGuid().ToString() };
            //await saga.Handle(orderFailed, context).ConfigureAwait(false);
			
        }
    }
}
