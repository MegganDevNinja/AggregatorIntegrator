using System;
using System.Threading.Tasks;
using Azure.Identity;
using Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PoS;
using Xunit;

namespace AggregatorIntegrator.Tests.ServiceTests
{
	public class OHEICSServiceTests
	{
		void ConfigureServices(IServiceCollection services)
		{
			var configuration = new ConfigurationBuilder()
				.AddAzureAppConfiguration(options =>
				{
					options.Connect("Endpoint=https://appcs-aggint-dev.azconfig.io;Id=0pIA-lf-s0:bozPIhK07hf+JE7F9qtA;Secret=s3TpGeF4zLHU9iT94lTe0YssYb7hX1hxWSNGFvBfHww=")
					.ConfigureKeyVault(kv => { kv.SetCredential(new DefaultAzureCredential()); });
				})
				.AddAzureKeyVault(new Uri("https://kv-aggint-dev.vault.azure.net/"), new DefaultAzureCredential())
				.Build();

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


			services.Configure<Settings>(configuration.GetSection("Settings"));
		}


		[Fact]
		public async Task ConfirmIfOHEICSIsUp()
		{
			var serviceCollection = new ServiceCollection();

			ConfigureServices(serviceCollection);

			await using var services = serviceCollection.BuildServiceProvider();

			var OHEICSService = services.GetRequiredService<OHEICSService>();
			var stores = await OHEICSService.GetStores(Contracts.OrderAggregator.MrD);
			Assert.NotEmpty(stores.Value);

		}
	}
}
