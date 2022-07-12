using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Tests.MrDScenarios.PosFailedDeclinedFailed;
using Microsoft.Extensions.DependencyInjection;
using NServiceBus;
using Xunit;
using static NServiceBus.Extensions.IntegrationTesting.EndpointFixture;

namespace AggregatorIntegrator.Tests.MrDScenarios
{
	public class PosFailedDeclinedFailedTest : IClassFixture<TestFactory>
	{
		private readonly TestFactory _factory;

		public PosFailedDeclinedFailedTest(TestFactory factory) => _factory = factory;

		[Fact]
		public async Task ValidateFlow()
		{
			var session = _factory.Services.GetService<IMessageSession>();

			await ExecuteAndWaitForSagaCompletion<OrderSaga>(() => session.SendLocal(new PlaceOrder { Aggregator = Contracts.OrderAggregator.MrD, OrderId = "abc" }));
		}
	}
}
