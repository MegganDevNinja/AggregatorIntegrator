using Azure.Identity;
using Common;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MrD;
using PoS;
using UberEats;
using Utilities;

IConfiguration configuration;

IConfigurationRefresher _refresher = null;

void ConfigureServices(IServiceCollection services)
{
	configuration = new ConfigurationBuilder()
		.SetBasePath(Directory.GetCurrentDirectory())
		.AddJsonFile("appsettings.json", optional: false)
		.AddEnvironmentVariables()
		.AddAzureAppConfiguration(options =>
		{
			options.Connect("Endpoint=https://appcs-aggint-dev.azconfig.io;Id=0pIA-lf-s0:bozPIhK07hf+JE7F9qtA;Secret=s3TpGeF4zLHU9iT94lTe0YssYb7hX1hxWSNGFvBfHww=")
			.ConfigureRefresh(refresh =>
			{
				refresh.Register("SentinalVersion").SetCacheExpiration(TimeSpan.FromSeconds(60));
			}).ConfigureKeyVault(kv => { kv.SetCredential(new DefaultAzureCredential()); });

			_refresher = options.GetRefresher();
		})
		.Build();

	services.AddLogging(config =>
	{
		config.ClearProviders();
		config.AddConsole();
		config.SetMinimumLevel(LogLevel.Trace);
		config.AddConfiguration(configuration.GetSection("Logging"));
	});


	services.Configure<Settings>(configuration.GetSection("Settings"));
	services.Configure<MenuGenerationSettings>(configuration.GetSection("MenuGenerationSettings"));

	services.AddHttpClient(Constants.OHEICSClient, config =>
	{
		config.BaseAddress = new Uri("https://bksa-oheics-sws.oracleindustry.com");
	});
	services.AddHttpClient(Constants.MrDRSSPClient, config =>
	{
		var settings = new MenuGenerationSettings();
		configuration.Bind(nameof(MenuGenerationSettings), settings);
		config.BaseAddress = new Uri(settings.UploadSettings.Api.ApiEndpoint);
	});
	services.AddHttpClient(Constants.UberEatsClient, config =>
	{
		config.BaseAddress = new Uri("https://api.uber.com");
	});
	services.AddHttpClient(Constants.UberEatsLogin, config =>
	{
		config.BaseAddress = new Uri("https://login.uber.com");
	});

	services.AddTransient<OHEICSService>();
	services.AddTransient<UberEatsService>();
	services.AddTransient<MrDRSSPService>();
	services.AddSingleton<MrDMenuGenerator>();
	services.AddTransient<UberMenuGenerator>();
	services.AddTransient<BoltMenuGenerator>();
	services.AddTransient<TelemetryClient>();
	services.AddTransient<LookupDataGenerator>();
	services.AddTransient<SharepointImageUploader>();
	services.AddTransient<BlobStorageClient>();

}


void PrintMenu()
{
	Console.WriteLine("Exit = escape");
	Console.WriteLine("1 = Generate Store Lookup");
	Console.WriteLine("2 = Generate Item Lookup");
	Console.WriteLine("3 = Not Used");
	Console.WriteLine("4 = Copy Sharepoint images");
	Console.WriteLine("5 = MrD Menu upload");
	Console.WriteLine("6 = Create test order");
	Console.WriteLine("7 = Write OHEICS menu to file");
	Console.WriteLine("8 = Get negative items");
	Console.WriteLine("9 = Bolt Menu upload");
	Console.WriteLine("0 = Uber Menu upload");
}

var serviceCollection = new ServiceCollection();

ConfigureServices(serviceCollection);

await using var services = serviceCollection.BuildServiceProvider();

PrintMenu();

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
					// MrMenuSettings - Standard - 2330

					await lookupService.RefreshItemLookupData(AggregatorIntegrator.Contracts.OrderAggregator.MrD, "2330").ConfigureAwait(false);
					//await lookupService.RefreshItemLookupData("2331", AggregatorIntegrator.Contracts.OrderAggregator.MrD).ConfigureAwait(false);
				}
				break;
			case ConsoleKey.D3:
				{

				}
				break;
			case ConsoleKey.D4:
				{
					var uploader = services.GetRequiredService<SharepointImageUploader>();
					await uploader.GetMenuAndImagesAndSave("2330",AggregatorIntegrator.Contracts.OrderAggregator.MrD).ConfigureAwait(false);
				}
				break;
			case ConsoleKey.D5:
				{
					var menuGenerator = services.GetRequiredService<MrDMenuGenerator>();
					await menuGenerator.UpdateMrDMenus();
						//GenerateMrDMenu("2330", true, configuration["BaseImageUrl"]).ConfigureAwait(false);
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
					var menuGenerator = services.GetRequiredService<MrDMenuGenerator>();
					await menuGenerator.WriteOHEICSMenu("1546",AggregatorIntegrator.Contracts.OrderAggregator.MrD).ConfigureAwait(false);
				}
				break;
			case ConsoleKey.D8:
				{
					var menuGenerator = services.GetRequiredService<MrDMenuGenerator>();
					//await menuGenerator.GetAllNegativePricedItems("1526").ConfigureAwait(false);
				}
				break;
			case ConsoleKey.D9:
				{
					var menuGenerator = services.GetRequiredService<BoltMenuGenerator>();
					await menuGenerator.GenerateBoltMenu("not available", false).ConfigureAwait(false);
				}
				break;
			case ConsoleKey.D0:
				{
					var menuGenerator = services.GetRequiredService<UberMenuGenerator>();
					await menuGenerator.GenerateUberMenu("70e02b77-a8a0-4827-8c2f-2bc4eb964680", true, configuration["BaseImageUrl"]).ConfigureAwait(false);
				}
				break;
			default:
				Environment.Exit(0);
				break;
		}
		Console.WriteLine("Done");
		PrintMenu();
	}
} while ((Console.ReadKey(true).Key != ConsoleKey.Escape));

