using System.IO;
using AggregatorIntegrator.Contracts.Commands;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using MrD.Contracts.Commands;
using NServiceBus;
using NServiceBus.Extensions.IntegrationTesting;

namespace AggregatorIntegrator.Tests.TestFactories
{
	public class AggregatorOfflineFactory : WebApplicationFactory<AggregatorOfflineOrderSagaTests>
	{
		protected override IHostBuilder CreateHostBuilder() =>
			Host.CreateDefaultBuilder()
				.UseNServiceBus(ctxt =>
				{
					var endpoint = new EndpointConfiguration("AggregatorOfflineFactory");
					//endpoint.ConfigureTestEndpoint();
					endpoint.UseTransport<LearningTransport>();

					//transport.Routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, "AggregatorOfflineFactory");
					//transport.Routing().RouteToEndpoint(typeof(PoS.Contracts.Commands.PlaceOrder).Assembly, "AggregatorOfflineFactory");

					
					//endpoint.ConfigureTestEndpoint(transport =>
					//{
					//	tr
					//	var routing = transport.Routing;
					//	routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, "AggregatorOfflineFactory");
					//	routing().RouteToEndpoint(typeof(PoS.Contracts.Commands.PlaceOrder).Assembly, "AggregatorOfflineFactory");
					//});
					endpoint.UsePersistence<LearningPersistence>();

					return endpoint;
				})
				.ConfigureWebHostDefaults(b => b.UseStartup<AggregatorOfflineStartup>());

		protected override IHost CreateHost(IHostBuilder builder)
		{
			builder.UseContentRoot(Directory.GetCurrentDirectory());
			return base.CreateHost(builder);
		}
	}
}
