using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Events;
using CSharpFunctionalExtensions;
using Moq;
using MrD;
using MrD.Contracts.Commands;
using MrD.Handlers;
using NServiceBus.Testing;
using PoS.Contracts.Events;
using Xunit;

namespace AggregatorIntegrator.Tests
{
	public class IsolatedOrderSagaTests
	{

		[Fact]
		public async Task TestTimeoutOfOrderSaga()
		{
			var saga = new OrderSaga { Data = new OrderData { Aggregator = OrderAggregator.MrD } };
			var context = new TestableMessageHandlerContext();
			var timeout = new OrderTimedOut();
			await saga.Timeout(timeout, context).ConfigureAwait(false);

			Assert.IsType<MrDDeclineOrder>(context.SentMessages[0].Message);
		}

		[Fact]
		public async Task OrderFailedShouldRaiseSpecificEvent()
		{
			var saga = new OrderSaga { Data = new OrderData { Aggregator = OrderAggregator.MrD } };
			var context = new TestableMessageHandlerContext();
			var orderFailed = new OrderAbandoned { OrderId = Guid.NewGuid().ToString() };
			await saga.Handle(orderFailed, context).ConfigureAwait(false);

			Assert.IsType<MrDDeclineOrder>(context.SentMessages[0].Message);
		}

		[Fact]
		public async Task ShouldPublishOrderDeclined()
		{
			var mockService = new Mock<MrDService>();
			mockService.Setup(e => e.OrderFailed(It.IsAny<Uri>(), "error message")).Returns(Task.FromResult(Result.Success()));
			var handler = new DeclineOrderHandler(mockService.Object);
			var context = new TestableMessageHandlerContext();

			await handler.Handle(new DeclineOrder { OrderId = "1234" }, context).ConfigureAwait(false);

			Assert.IsType<MrD.Contracts.Events.MrDOrderDeclined>(context.PublishedMessages[0].Message);
		}

		[Fact(Skip = "Need a simulated environment to test retries")]
		public async Task ShouldPublishOrderDeclinedFailed()
		{
			var mockService = new Mock<MrDService>();
			mockService.Setup(e => e.OrderFailed(It.IsAny<Uri>(), "error message")).Returns(Task.FromResult(Result.Failure("Failure")));
			var handler = new DeclineOrderHandler(mockService.Object);
			var context = new TestableMessageHandlerContext();

			await handler.Handle(new DeclineOrder { OrderId = "1234" }, context).ConfigureAwait(false);

			Assert.IsType<MrD.Contracts.Events.MrDOrderDeclinedFailed>(context.PublishedMessages[0].Message);
		}
	}
}
