using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using MrD.Contracts.Commands;
using NServiceBus;
using NServiceBus.Extensions.IntegrationTesting;

namespace AggregatorIntegrator.Tests.MrDScenarios.PosFailedDeclinedSucceeded
{

	public class TestFactory : WebApplicationFactory<PosFailedDeclinedSucceededTest>
	{
		protected override IHostBuilder CreateHostBuilder() =>
			Host.CreateDefaultBuilder()
				.UseNServiceBus(_ =>
				{
					var endpoint = new EndpointConfiguration("PosFailedDeclinedSucceeded");
					endpoint.ConfigureTestEndpoint(transport =>
					{
						transport.Routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, "PosFailedDeclinedSucceeded");
						transport.Routing().RouteToEndpoint(typeof(PoS.Contracts.Commands.PlaceOrder).Assembly, "PosFailedDeclinedSucceeded");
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
