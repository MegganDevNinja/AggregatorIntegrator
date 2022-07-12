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
	public class AllOfflineFactory : WebApplicationFactory<AllOfflineOrderSagaTests>
	{
		protected override IHostBuilder CreateHostBuilder() =>
			Host.CreateDefaultBuilder()
				.UseNServiceBus(ctxt =>
				{
					var endpoint = new EndpointConfiguration("AllOfflineFactory");
					endpoint.ConfigureTestEndpoint(transport =>
					{
						transport.Routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, "AllOfflineFactory");
						transport.Routing().RouteToEndpoint(typeof(PoS.Contracts.Commands.PlaceOrder).Assembly, "AllOfflineFactory");
					});
					endpoint.UsePersistence<LearningPersistence>();

					return endpoint;
				})
				.ConfigureWebHostDefaults(b => b.UseStartup<AllOfflineStartup>());

		protected override IHost CreateHost(IHostBuilder builder)
		{
			builder.UseContentRoot(Directory.GetCurrentDirectory());
			return base.CreateHost(builder);
		}
	}
}
