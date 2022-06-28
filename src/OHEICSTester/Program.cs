using Common;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MrD;
using OHEICSTester;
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
				   services.AddHttpClient(Constants.MrDRSSPClient, config =>
				   {
					   config.BaseAddress = new Uri("https://rssp-api.qa.mrd.com");
				   });
				   services.Configure<Settings>(configuration.GetSection("Settings"));
				   services.AddTransient<OHEICSService>();
				   services.AddTransient<MrDRSSPService>();
				   services.AddTransient<MenuGenerator>();
				   services.AddTransient<TelemetryClient>();
				   services.AddTransient<LookupDataGenerator>();
			   }).UseConsoleLifetime();

var host = builder.Build();

using (var serviceScope = host.Services.CreateScope())
{
	var services = serviceScope.ServiceProvider;

	Console.WriteLine("Exit = escape");
	Console.WriteLine("1 = Generate Lookup");
	Console.WriteLine("2 = Menu Generator");


	do
	{
		while (!Console.KeyAvailable)
		{
			switch (Console.ReadKey().Key)
			{
				case ConsoleKey.D1:
					var lookupService = services.GetRequiredService<LookupDataGenerator>();
					await lookupService.RefreshLookupData();
					Console.WriteLine("Done");
					break;
				case ConsoleKey.D2:
					try
					{
						var oheicsService = services.GetRequiredService<OHEICSService>();
						if (true)
						{
							var menuGenerator = services.GetRequiredService<MenuGenerator>();
							//await menuGenerator.GetMenuAndImagesAndSave("1526");
							//await menuGenerator.GetSymphonyMenuItems("1526");
							//await menuGenerator.WriteMenuForReport("1526");
							await menuGenerator.GetMrDMenu("1526", true).ConfigureAwait(false);
						}
						else
						{
							var modifiers = new List<AggregatorIntegrator.Contracts.Order.Item>()
							{
								new AggregatorIntegrator.Contracts.Order.Item
								(
									"27486",
									10,
									1,
									new List<AggregatorIntegrator.Contracts.Order.Item>
									{
										new AggregatorIntegrator.Contracts.Order.Item("27409",0,1, new List<AggregatorIntegrator.Contracts.Order.Item>
										{
											new AggregatorIntegrator.Contracts.Order.Item("27217", 0, 1, null)
										})
									}
								)
							};
							var result = await oheicsService.CreateOrder(AggregatorIntegrator.Contracts.Order.CreateOrder(
								"123a",
								"1",
								"1526",
								new List<AggregatorIntegrator.Contracts.Order.Item>
								{
									new AggregatorIntegrator.Contracts.Order.Item("26862", 0, 1, modifiers)
								},
								AggregatorIntegrator.Contracts.OrderStatus.SentToPoS,
								AggregatorIntegrator.Contracts.OrderAggregator.MrD
							)).ConfigureAwait(false);

							Console.WriteLine(result.IsFailure);
						}
					}
					catch (Exception)
					{
						Console.WriteLine("Error Occured");
					}
					break;
				default:
					Environment.Exit(0);
					break;
			}
		}
	} while ((Console.ReadKey(true).Key != ConsoleKey.Escape));
}
