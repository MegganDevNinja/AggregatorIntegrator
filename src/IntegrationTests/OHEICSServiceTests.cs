using System;
using System.Threading.Tasks;
using Azure.Identity;
using Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PoS;
using Xunit;

namespace AggregatorIntegrator.Tests.ServiceTests
{
	public class OHEICSServiceTests
	{
		[Fact]
		public async Task ConfirmIfOHEICSIsUp()
		{
			var configuration = new ConfigurationBuilder()
				.AddAzureKeyVault(new Uri("https://kv-aggint-dev.vault.azure.net/"), new DefaultAzureCredential())
				.Build();

			var builder = new HostBuilder()
						   .ConfigureServices((hostContext, services) =>
						   {
							   services.AddHttpClient(Constants.OHEICSClient, config =>
							   {
								   config.BaseAddress = new Uri("https://bksa-oheics-sws.oracleindustry.com");
							   });
							   services.AddHttpClient(Constants.MrDRSSPClient, config =>
							   {
								   config.BaseAddress = new Uri("https://rssp-api.qa.mrd.com");
							   });
							   services.AddHttpClient(Constants.UberEatsClient, config =>
							   {
								   config.BaseAddress = new Uri("https://api.uber.com");
							   });
							   services.AddHttpClient(Constants.UberEatsLogin, config =>
							   {
								   config.BaseAddress = new Uri("https://login.uber.com");
							   });
							   services.AddOptions<Settings>().Bind(configuration);
							   services.AddTransient<OHEICSService>();
							   //services.AddTransient<UberEatsService>();
							   //services.AddTransient<MrDRSSPService>();
							   //services.AddTransient<MenuGenerator>();
							   //services.AddTransient<UberMenuGenerator>();
							   //services.AddTransient<BoltMenuGenerator>();
							   //services.AddTransient<TelemetryClient>();
							   //services.AddTransient<LookupDataGenerator>();
						   }).UseConsoleLifetime();

			var host = builder.Build();

			using (var serviceScope = host.Services.CreateScope())
			{
				var services = serviceScope.ServiceProvider;

				var OHEICSService = services.GetRequiredService<OHEICSService>();
				var stores = await OHEICSService.GetStores(Contracts.OrderAggregator.MrD);
				Assert.NotEmpty(stores.Value);
			}
		}
	}
}
