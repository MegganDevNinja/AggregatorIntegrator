using System;
using System.IO;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Commands;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using MrD;
using MrD.Contracts.Commands;
using MrD.Contracts.Events;
using MrD.Handlers;
using NServiceBus;
using NServiceBus.Extensions.IntegrationTesting;
using NServiceBus.Testing;
using PoS.Contracts.Events;
using Xunit;
using static NServiceBus.Extensions.IntegrationTesting.EndpointFixture;

namespace AggregatorIntegrator.Tests
{
	public class OrderSagaTests : IClassFixture<OrderSagaTests.TestFactory>
    {
		private readonly TestFactory _factory;

		public OrderSagaTests(TestFactory factory) => _factory = factory;

		[Fact]
		public async Task TestSuccessOrderSaga()
		{
			var session = _factory.Services.GetService<IMessageSession>();

			var result = await ExecuteAndWaitForSagaCompletion<OrderSaga>(() => session.SendLocal(new PlaceOrder { Aggregator = Contracts.OrderAggregator.MrD, OrderId = "adf" }));
		}

		[Fact]
		public async Task OrderFailedShouldRaiseSpecificEvent()
        {
			var saga = new OrderSaga { Data = new OrderData { Aggregator = Contracts.OrderAggregator.MrD } };
			var context = new TestableMessageHandlerContext();
			var orderFailed = new OrderAbandoned { OrderId = Guid.NewGuid().ToString() };
			await saga.Handle(orderFailed, context).ConfigureAwait(false);

			Assert.IsType<MrDDeclineOrder>(context.SentMessages[0].Message);
		}

		[Fact]
		public async Task ShouldPublishOrderDeclined()
		{
			var mockService = new Mock<MrDService>();
			mockService.Setup(e => e.OrderFailed(It.IsAny<string>())).Returns(Task.FromResult(Result.Success()));
			var handler = new DeclineOrderHandler(mockService.Object);
			var context = new TestableMessageHandlerContext();

			await handler.Handle(new DeclineOrder { OrderId = "1234"}, context).ConfigureAwait(false);

			Assert.IsType<OrderDeclined>(context.PublishedMessages[0].Message);
		}

		[Fact]
		public async Task ShouldPublishOrderDeclinedFailed()
		{
			var mockService = new Mock<MrDService>();
			mockService.Setup(e => e.OrderFailed(It.IsAny<string>())).Returns(Task.FromResult(Result.Failure("Failure")));
			var handler = new DeclineOrderHandler(mockService.Object);
			var context = new TestableMessageHandlerContext();

			await handler.Handle(new DeclineOrder { OrderId = "1234" }, context).ConfigureAwait(false);

			Assert.IsType<OrderDeclinedFailed>(context.PublishedMessages[0].Message);
		}

		public class TestFactory : WebApplicationFactory<OrderSagaTests>
		{
			protected override IHostBuilder CreateHostBuilder() =>
				Host.CreateDefaultBuilder()
					.UseNServiceBus(ctxt =>
					{
						var endpoint = new EndpointConfiguration("OrderSagaTests");
						endpoint.ConfigureTestEndpoint(transport =>
						{
							transport.Routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, "OrderSagaTests");
							transport.Routing().RouteToEndpoint(typeof(PoS.Contracts.Commands.PlaceOrder).Assembly, "OrderSagaTests");
						});
						endpoint.UsePersistence<LearningPersistence>();

						return endpoint;
					})
					.ConfigureWebHostDefaults(b => b.UseStartup<Startup>());

			protected override IHost CreateHost(IHostBuilder builder)
			{
				builder.UseContentRoot(Directory.GetCurrentDirectory());
				return base.CreateHost(builder);
			}
		}
	}
}
