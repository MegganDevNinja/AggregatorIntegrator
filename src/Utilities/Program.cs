using Common;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MrD;
using PoS;
using UberEats;
using Utilities;

var configuration = new ConfigurationBuilder()
			.SetBasePath(Directory.GetCurrentDirectory())
			.AddJsonFile("appsettings.json", optional: false)
			.AddEnvironmentVariables()
			.Build();

var builder = new HostBuilder()
				.ConfigureLogging(logging => logging.AddConsole())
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
				   services.Configure<Settings>(configuration.GetSection("Settings"));
				   services.AddTransient<OHEICSService>();
				   services.AddTransient<UberEatsService>();
				   services.AddTransient<MrDRSSPService>();
				   services.AddTransient<MenuGenerator>();
				   services.AddTransient<UberMenuGenerator>();
				   services.AddTransient<BoltMenuGenerator>();
				   services.AddTransient<TelemetryClient>();
				   services.AddTransient<LookupDataGenerator>();
				   services.AddTransient<SharepointImageUploader>();
			   }).UseConsoleLifetime();

var host = builder.Build();

using (var serviceScope = host.Services.CreateScope())
{
	var services = serviceScope.ServiceProvider;

	Console.WriteLine("Exit = escape");
	Console.WriteLine("1 = Generate Store Lookup");
	Console.WriteLine("2 = Generate Item Lookup");
	Console.WriteLine("3 = Menu Generator");
	Console.WriteLine("4 = Copy Sharepoint images");
	Console.WriteLine("5 = MrD Menu upload");
	Console.WriteLine("6 = Create test order");
	Console.WriteLine("7 = Write OHEICS menu to file");
	Console.WriteLine("8 = Get negative items");
	Console.WriteLine("9 = Bolt Menu upload");
	Console.WriteLine("0 = Uber Menu upload");
	Console.WriteLine("a = Export items without obj num");

	do
	{
		while (!Console.KeyAvailable)
		{
			switch (Console.ReadKey().Key)
			{
				case ConsoleKey.D1:
					{
						var lookupService = services.GetRequiredService<LookupDataGenerator>();
						await lookupService.RefreshLookupData().ConfigureAwait(false);
					}
					break;
				case ConsoleKey.D2:
					{
						var lookupService = services.GetRequiredService<LookupDataGenerator>();
						await lookupService.RefreshItemLookupData("1526").ConfigureAwait(false);
					}
					break;
				case ConsoleKey.D3:
					{
						var menuGenerator = services.GetRequiredService<MenuGenerator>();
						// Uber 1547
						// mr D 1526
						await menuGenerator.WriteSymphonyMenuItems("1547").ConfigureAwait(false);
					}
					break;
				case ConsoleKey.D4:
					{
						var uploader = services.GetRequiredService<SharepointImageUploader>();
						await uploader.GetMenuAndImagesAndSave("1526").ConfigureAwait(false);
					}
					break;
				case ConsoleKey.D5:
					{
						var menuGenerator = services.GetRequiredService<MenuGenerator>();
						await menuGenerator.GenerateMrDMenu("1526", false).ConfigureAwait(false);
					}
					break;
				case ConsoleKey.D6:
					{
						var oheicsService = services.GetRequiredService<OHEICSService>();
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
					}
					break;
				case ConsoleKey.D7:
					{
						var menuGenerator = services.GetRequiredService<MenuGenerator>();
						await menuGenerator.WriteOHEICSMenu("1526").ConfigureAwait(false);
					}
					break;
				case ConsoleKey.D8:
					{
						var menuGenerator = services.GetRequiredService<MenuGenerator>();
						await menuGenerator.GetAllNegativePricedItems("1526").ConfigureAwait(false);
					}
					break;
				case ConsoleKey.D9:
					{
						var menuGenerator = services.GetRequiredService<BoltMenuGenerator>();
						await menuGenerator.GenerateBoltMenu("1526", false).ConfigureAwait(false);
					}
					break;
				case ConsoleKey.D0:
					{
						var menuGenerator = services.GetRequiredService<UberMenuGenerator>();
						await menuGenerator.GenerateUberMenu("70e02b77-a8a0-4827-8c2f-2bc4eb964680", true, configuration["BaseImageUrl"]).ConfigureAwait(false);
					}
					break;
				case ConsoleKey.A:
					{
						var menuGenerator = services.GetRequiredService<MenuGenerator>();
						await menuGenerator.WriteMissingSymphonyItems("1526").ConfigureAwait(false);
					}
					break;
				default:
					Environment.Exit(0);
					break;
			}
			Console.WriteLine("Done");
		}
	} while ((Console.ReadKey(true).Key != ConsoleKey.Escape));
}
