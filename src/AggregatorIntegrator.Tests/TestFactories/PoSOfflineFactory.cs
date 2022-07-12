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
	public class PoSOfflineFactory : WebApplicationFactory<PoSOfflineOrderSagaTests>
	{
		protected override IHostBuilder CreateHostBuilder() =>
			Host.CreateDefaultBuilder()
				.UseNServiceBus(ctxt =>
				{
					var endpoint = new EndpointConfiguration("PoSOfflineFactory");
					endpoint.ConfigureTestEndpoint(transport =>
					{
						transport.Routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, "PoSOfflineFactory");
						transport.Routing().RouteToEndpoint(typeof(PoS.Contracts.Commands.PlaceOrder).Assembly, "PoSOfflineFactory");
					});
					endpoint.UsePersistence<LearningPersistence>();

					return endpoint;
				})
				.ConfigureWebHostDefaults(b => b.UseStartup<PoSOfflineStartup>());

		protected override IHost CreateHost(IHostBuilder builder)
		{
			builder.UseContentRoot(Directory.GetCurrentDirectory());
			return base.CreateHost(builder);
		}
	}
}
