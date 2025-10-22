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
using Utilities.Factories;
using Utilities.Interfaces;
using Utilities.MenuBase;
using Utilities.MenuGenerators.Kiosk;
using Utilities.MenuGenerators.MrD;
using Utilities.MenuGenerators.UberEats;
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
	services.AddFeatureManagement(configuration);
	services.AddTransient<TelemetryClient>();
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
	Console.WriteLine("t = Transaction Services Menu");
	Console.WriteLine("d = Transaction Services MrD Menu");
	Console.WriteLine("k = Transaction Services Kiosk Menu");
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
			case ConsoleKey.K:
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

