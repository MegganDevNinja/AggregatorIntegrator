using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Tests.MrDScenarios.PosFailedDeclinedSucceeded;
using Microsoft.Extensions.DependencyInjection;
using NServiceBus;
using Xunit;
using static NServiceBus.Extensions.IntegrationTesting.EndpointFixture;

namespace AggregatorIntegrator.Tests.MrDScenarios
{
	public class PosFailedDeclinedSucceededTest : IClassFixture<TestFactory>
	{
		private readonly TestFactory _factory;

		public PosFailedDeclinedSucceededTest(TestFactory factory) => _factory = factory;

		[Fact]
		public async Task ValidateFlow()
		{
			var session = _factory.Services.GetService<IMessageSession>();

			await ExecuteAndWaitForSagaCompletion<OrderSaga>(() => session.SendLocal(new PlaceOrder { Aggregator = Contracts.OrderAggregator.MrD, OrderId = "abc" }));
		}

	}
}
