using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Tests.TestFactories;
using Microsoft.Extensions.DependencyInjection;
using NServiceBus;
using Xunit;
using static NServiceBus.Extensions.IntegrationTesting.EndpointFixture;

namespace AggregatorIntegrator.Tests
{
	public class AggregatorOfflineOrderSagaTests : IClassFixture<AggregatorOfflineFactory>
	{
		private AggregatorOfflineFactory _factory;

		public AggregatorOfflineOrderSagaTests(AggregatorOfflineFactory factory) => _factory = factory;

		[Fact]
		public async Task TestOheicsOfflineOrderSaga()
		{
			var session = _factory.Services.GetService<IMessageSession>();

			var result = await ExecuteAndWaitForSagaCompletion<OrderSaga>(() => session.SendLocal(new PlaceOrder { Aggregator = OrderAggregator.MrD, OrderId = "adf" }));
		}
	}
}
