
using Common;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PoS;

var configuration = new ConfigurationBuilder()
			.SetBasePath(Directory.GetCurrentDirectory())
			.AddJsonFile("appsettings.json", optional: false)
			.AddEnvironmentVariables()
			.Build();

var builder = new HostBuilder()
			   .ConfigureServices((hostContext, services) =>
			   {
				   services.AddHttpClient(Constants.OHEICSClient, config =>
				   {
					   config.BaseAddress = new Uri("https://bksa-oheics-sws.oracleindustry.com");
				   });
				   services.Configure<Settings>(configuration.GetSection("Settings"));
				   services.AddTransient<OHEICSService>();
				   services.AddTransient<TelemetryClient>();
			   }).UseConsoleLifetime();

var host = builder.Build();

using (var serviceScope = host.Services.CreateScope())
{
	var services = serviceScope.ServiceProvider;

	try
	{
		var myService = services.GetRequiredService<OHEICSService>();
		var modifiers = new List<AggregatorIntegrator.Contracts.Order.Item>
		{
			new AggregatorIntegrator.Contracts.Order.Item
			(
				"26387",
				10,
				1,
				null
			)
		};
		var result = await myService.CreateOrder(AggregatorIntegrator.Contracts.Order.CreateOrder(
			"123",
			"1",
			"1526",
			Enumerable.Range(1, 4).Select(x => new AggregatorIntegrator.Contracts.Order.Item(
				"26387",
				10,
				x,
				modifiers
			)).ToList(),
			AggregatorIntegrator.Contracts.OrderStatus.SentToPoS,
			AggregatorIntegrator.Contracts.OrderAggregator.MrD
		)).ConfigureAwait(false);

		Console.WriteLine(result.IsFailure);
	}
	catch (Exception)
	{
		Console.WriteLine("Error Occured");
	}
}


