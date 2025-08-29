using AggregatorIntegrator.Contracts;
using Azure.Data.Tables;
using Azure.Identity;
using Common;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.FeatureManagement;
using MrD;
using Persistence;
using PoS;
using PoS.TransactionServices;
using TransactionServices;
using UberEats;
using Utilities;
using Utilities.Factories;
using Utilities.Services;
using Utilities.Strategies;

IConfiguration configuration;

IConfigurationRefresher _refresher = null;

void ConfigureServices(IServiceCollection services)
{
	configuration = new ConfigurationBuilder()
		.SetBasePath(Directory.GetCurrentDirectory())
		.AddJsonFile("appsettings.json", optional: true)
		.AddEnvironmentVariables()
		.AddAzureAppConfiguration(options =>
		{
			options.Connect("Endpoint=https://appcs-aggint-dev.azconfig.io;Id=0pIA-lf-s0:bozPIhK07hf+JE7F9qtA;Secret=s3TpGeF4zLHU9iT94lTe0YssYb7hX1hxWSNGFvBfHww=")
			.UseFeatureFlags()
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

	services.AddHttpClient(Common.Constants.OHEICSClient, config =>
	{
		config.BaseAddress = new Uri("https://bksa-oheics-sws.oracleindustry.com");
	});
	services.AddHttpClient(Common.Constants.MrDRSSPClient, config =>
	{
		var settings = new MenuGenerationSettings();
		configuration.Bind(nameof(MenuGenerationSettings), settings);
		config.BaseAddress = new Uri(settings.MrD.Api.ApiEndpoint);
	});
	services.AddHttpClient(Common.Constants.UberEatsClient, config =>
	{
		config.BaseAddress = new Uri("https://api.uber.com");
	});
	services.AddHttpClient(Common.Constants.UberEatsLogin, config =>
	{
		config.BaseAddress = new Uri("https://login.uber.com");
	});
	services.AddHttpClient(Common.Constants.MrDRSSPMenuClient, config =>
	{
		config.BaseAddress = new Uri("https://api.pp.mrd.com");
	});
	services.AddHttpClient(Common.Constants.TransactionServiceClient, config =>
	{
		config.BaseAddress = new Uri(configuration[$"{nameof(Settings)}:{nameof(Settings.TSApiSettings)}:{nameof(Settings.TSApiSettings.ApiEndpoint)}"]);
	});

	services.AddHttpClient(Common.Constants.TransationServiceAuthClient, config =>
	{
		config.BaseAddress = new Uri(configuration[$"{nameof(Settings)}:{nameof(Settings.TSAuthApiSettings)}:{nameof(Settings.TSAuthApiSettings.ApiEndpoint)}"]);
	});

	services.AddTransient<OHEICSService>();
	services.AddTransient<TransactionService>();
	services.AddHostedService<TokenService>();
	services.AddMemoryCache();
	services.AddSingleton(typeof(ICacheService), typeof(CacheService));
	services.AddScoped<ITokenService, TokenService>();
	services.AddScoped<IBlobClientService, BlobClientService>();
	services.AddScoped<IBlobClientFactory, BlobClientFactory>();
	services.AddScoped<ITSAuthenticationService, TSAuthenticationService>();
	services.AddScoped<ITSMenuBuilder, TSMenuBuilder>();
	services.AddScoped<IMenuGeneratorBuilder, MenuGeneratorBuilder>();
	services.AddScoped<IUberVariantBuilder, UberVariantBuilder>();
	services.AddScoped<IMrDVariantBuilder, MrDVariantBuilder>();
	services.AddScoped<IKioskVariantBuilder, KioskVariantBuilder>();
	services.AddScoped<IVariantCreationStrategy, AlaCarteVariantStrategy>();
	services.AddScoped<IVariantCreationStrategy, MediumVariantStrategy>();
	services.AddScoped<IVariantCreationStrategy, LargeVariantStrategy>();
	services.AddScoped<IVariantCreationStrategy, StandaloneVariantStrategy>();
	services.AddScoped<IVariantCreationStrategy, GroupedMealsStrategy>();
	services.AddScoped<IVariantCreationStrategy, OutlierItemsStrategy>();
	services.AddScoped<IVariantStrategyFactory, VariantStrategyFactory>();
	services.AddScoped<TSSignInService>();
	services.AddTransient<UberService>();
	services.AddTransient<MrDRSSPService>();
	services.AddSingleton<MrDMenuGenerator>();
	services.AddTransient<UberMenuGenerator>();
	services.AddTransient<BoltMenuGenerator>();
	services.AddFeatureManagement(configuration);
	services.AddTransient<TelemetryClient>();
	services.AddTransient<LookupDataGenerator>();
	services.AddTransient<SharepointImageUploader>();
	services.AddTransient<BlobStorageClient>();
	services.AddTransient<MenuExporter>();
	services.AddTransient<Repository>();
	services.AddTransient<TransactionServicesMenuGenerator>();
	services.AddTransient<TransactionServicesMrDMenuGenerator>();
	services.AddTransient<TransactionServicesKioskMenuGenerator>();
	services.AddSingleton<TableServiceClient>(client =>
	{
		return new TableServiceClient(configuration["Settings:StorageConnectionString"]);
	});
}


void PrintMenu()
{
	Console.WriteLine("Exit = escape");
	Console.WriteLine("1 = Refresh lookup data");
	Console.WriteLine("2 = Export Menu");
	Console.WriteLine("3 = Not Used");
	Console.WriteLine("4 = Copy Sharepoint images");
	Console.WriteLine("5 = MrD Menu upload");
	Console.WriteLine("6 = Create test order");
	Console.WriteLine("7 = Write OHEICS menu to file");
	Console.WriteLine("8 = Get negative items");
	Console.WriteLine("9 = Bolt Menu upload");
	Console.WriteLine("0 = Uber Menu upload");
	Console.WriteLine("k = Kiosk Menu Generate");
	Console.WriteLine("t = Transaction Services Menu"); 
	Console.WriteLine("d = Transaction Services MrD Menu");
	Console.WriteLine("q = Transaction Services Kiosk Menu");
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
					await lookupService.RefreshItemLookupData(OrderAggregator.MrD, "2330");
				}
				break;
			case ConsoleKey.D2:
				{
					var menuExporter = services.GetRequiredService<MenuExporter>();

					await menuExporter.ExportMenuToStorage("2330", OrderAggregator.MrD,p => true);
					
				}
				break;
			case ConsoleKey.D3:
				{

				}
				break;
			case ConsoleKey.D4:
				{
					var uploader = services.GetRequiredService<SharepointImageUploader>();
					await uploader.GetMenuAndImagesAndSave("2330", OrderAggregator.MrD).ConfigureAwait(false);
				}
				break;
			case ConsoleKey.D5:
				{
					var menuGenerator = services.GetRequiredService<MrDMenuGenerator>();
					await menuGenerator.UpdateMrDMenus();
						//GenerateMrDMenu("2330", true, configuration["BaseImageUrl"]).ConfigureAwait(false);
				}
				break;
			//case ConsoleKey.D6:
			//	{
			//		var oheicsService = services.GetRequiredService<OHEICSService>();
			//		var modifiers = new List<Order.Item>()
			//				{
			//					new Order.Item
			//					(
			//						"27486",
			//						10,
			//						1,
			//						new List<Order.Item>
			//						{
			//							new Order.Item("27409",0,1, new List<Order.Item>
			//							{
			//								new Order.Item("27217", 0, 1, null)
			//							})
			//						}
			//					)
			//				};
			//		var result = await oheicsService.CreateOrder(Order.CreateOrder(
			//			"123a",
			//			"1",
			//			"1526",
			//			new List<Order.Item>
			//			{
			//						new Order.Item("26862", 0, 1, modifiers)
			//			},
			//			OrderStatus.SentToPoS,
			//			OrderAggregator.MrD
			//		)).ConfigureAwait(false);
			//	}
			//	break;
			case ConsoleKey.D7:
				{
					var menuGenerator = services.GetRequiredService<MrDMenuGenerator>();
					await menuGenerator.WriteOHEICSMenu("2968", OrderAggregator.MrD).ConfigureAwait(false);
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
					await menuGenerator.CreateUberEatsMenu().ConfigureAwait(false);
				}
				break;
			case ConsoleKey.T:
				{
					var menuGenerator = services.GetRequiredService<TransactionServicesMenuGenerator>();
					await menuGenerator.CreateUberEatsMenu().ConfigureAwait(false);
				}
				break;
			case ConsoleKey.D:
				{
					var menuGenerator = services.GetRequiredService<TransactionServicesMrDMenuGenerator>();
					await menuGenerator.MenuGenerator().ConfigureAwait(false);
				}
				break;
			case ConsoleKey.Q:
				{
					var menuGenerator = services.GetRequiredService<TransactionServicesKioskMenuGenerator>();
					await menuGenerator.MenuGenerator("101015").ConfigureAwait(false);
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

