using System;
using Automation;
using Automation.Services;
using Azure.Data.Tables;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.Security.KeyVault.Secrets;
using Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.FeatureManagement;
using MrD;
using Persistence;
using PoS;
using PoS.TransactionServices;
using TransactionServices;
using UberEats;
using Utilities;
using Utilities.Factories;
using Utilities.Interfaces;
using Utilities.MenuBase;
using Utilities.MenuGenerators.Kiosk;
using Utilities.MenuGenerators.MrD;
using Utilities.MenuGenerators.UberEats;
using Utilities.Strategies;

var host = new HostBuilder()
.ConfigureFunctionsWebApplication()
.ConfigureAppConfiguration((context, config) =>
{
	var settings = config.Build();

	string appConfigurationConnectionString = settings["AppConfigurationConnectionString"] ?? throw new InvalidOperationException("AppConfigurationConnectionString is missing.");

	config.AddAzureAppConfiguration(options =>
	{
		options.Connect(appConfigurationConnectionString)
			   .UseFeatureFlags()
			   .ConfigureKeyVault(kv =>
			   {
				   kv.SetCredential(new DefaultAzureCredential());
			   });
	});
})
.ConfigureServices((context, services) =>
{
	services.AddFeatureManagement(context.Configuration);
	services.AddTransient<OHEICSService>();
	services.AddTransient<TransactionService>();
	services.AddTransient<Repository>();
	services.AddMemoryCache();
	services.AddSingleton(typeof(ICacheService), typeof(CacheService));
	services.AddScoped<ITokenService, TokenService>();
	services.AddScoped<IBlobClientService, BlobClientService>();
	services.AddScoped<IBlobClientFactory, BlobClientFactory>();
	services.AddScoped<ITSAuthenticationService, TSAuthenticationService>();
	services.AddScoped<TSSignInService>();
	services.AddTransient<UberService>();
	services.AddTransient<MrDRSSPService>();
	services.AddTransient<TransactionService>();
	services.AddTransient<TransactionServicesMenuGenerator>();
	services.AddTransient<TransactionServicesMrDMenuGenerator>();
	services.AddTransient<ResetOraclePassword>();
	services.AddSingleton<IPasswordResetService, PasswordResetService>();
	services.AddSingleton<IBrowserAutomationService, BrowserAutomationService>();
	services.AddSingleton<ISecretClientFactory, SecretClientFactory>();
	services.AddTransient<BKPriceUpdate>();
	services.AddSingleton<IPriceUpdateService, PriceUpdateService>();
	services.AddScoped<ITSMenuBuilder, TSMenuBuilder>();
	services.AddScoped<IMenuGeneratorBuilder, MenuGeneratorBuilder>();
	services.AddScoped<IVariantStrategyFactory, VariantStrategyFactory>();
	services.AddScoped<IMrDVariantBuilder, MrDVariantBuilder>();
	services.AddScoped<IUberVariantBuilder, UberVariantBuilder>();
	services.AddScoped<IKioskVariantBuilder, KioskVariantBuilder>();
	services.AddScoped<IVariantCreationStrategy, AlaCarteVariantStrategy>();
	services.AddScoped<IVariantCreationStrategy, MediumVariantStrategy>();
	services.AddScoped<IVariantCreationStrategy, LargeVariantStrategy>();
	services.AddScoped<IVariantCreationStrategy, StandaloneVariantStrategy>();
	services.AddScoped<IVariantCreationStrategy, GroupedMealsStrategy>();
	services.AddScoped<IVariantCreationStrategy, OutlierItemsStrategy>();
	services.AddScoped<IVariantStrategyFactory, VariantStrategyFactory>();



	services.AddSingleton(serviceProvider =>
			{
				return new ArmClient(new DefaultAzureCredential(new DefaultAzureCredentialOptions
				{
					ExcludeAzureCliCredential = false,
					ExcludeManagedIdentityCredential = false,
					ExcludeEnvironmentCredential = true,
					ExcludeVisualStudioCredential = true,
					ExcludeAzurePowerShellCredential = true,
					ExcludeInteractiveBrowserCredential = true,
					ExcludeVisualStudioCodeCredential = true
				}));
			});

	services.AddTransient(typeof(IQueueLengthService), typeof(QueueLengthService));
	services.AddTransient(typeof(IAutoScaleService), typeof(AutoScaleService));

	services.AddOptions<MenuGenerationSettings>().Configure<IConfiguration>((options, configuration) =>
	{
		configuration.GetSection(nameof(MenuGenerationSettings)).Bind(options);
	});
	services.AddOptions<Settings>().Configure<IConfiguration>((options, configuration) =>
	{
		configuration.GetSection(nameof(Settings)).Bind(options);
	});

	services.AddSingleton<TableServiceClient>(client =>
	{
		return new TableServiceClient(context.Configuration["Settings:StorageConnectionString"]);
	});

	services.AddSingleton<SecretClient>(client =>
	{
		var settings = new Settings();
		context.Configuration.Bind(nameof(Settings), settings);

		if (string.IsNullOrWhiteSpace(settings.KeyVaultUri))
			throw new InvalidOperationException("Missing KeyVaultUri in production config.");

		return new SecretClient(new Uri(settings.KeyVaultUri), new DefaultAzureCredential());
	});

	services.AddOptions<AzureCredentials>().Configure<IConfiguration>((options, configuration) =>
	{
		configuration.GetSection(nameof(AzureCredentials)).Bind(options);
	});

	services.AddApplicationInsightsTelemetry();

	services.AddHttpClient();

	services.AddHttpClient(Common.Constants.OHEICSClient, config =>
	{
		var settings = new Settings();
		context.Configuration.Bind(nameof(Settings), settings);
		config.BaseAddress = new Uri(settings.OheicsSettings.ApiEndpoint);
	});

	services.AddHttpClient(Common.Constants.MrDRSSPClient, config =>
	{
		var settings = new MenuGenerationSettings();
		context.Configuration.Bind(nameof(MenuGenerationSettings), settings);
		config.BaseAddress = new Uri(settings.MrD.Api.ApiEndpoint);
	});

	services.AddHttpClient(Common.Constants.UberEatsClient, config =>
	{
		var settings = new Settings();
		context.Configuration.Bind(nameof(Settings), settings);
		config.BaseAddress = new Uri(settings.UberEatsApiSettings.ApiEndpoint);
	});

	services.AddHttpClient(Common.Constants.UberEatsLogin, config =>
	{
		var settings = new Settings();
		context.Configuration.Bind(nameof(Settings), settings);
		config.BaseAddress = new Uri(settings.UberEatsLoginSettings.ApiEndpoint);
	});

	services.AddHttpClient(Common.Constants.TransactionServiceClient, config =>
	{
		config.BaseAddress = new Uri(context.Configuration[$"{nameof(Settings)}:{nameof(Settings.TSApiSettings)}:{nameof(Settings.TSApiSettings.ApiEndpoint)}"]
			?? throw new InvalidOperationException("TSApiSettings.ApiEndpoint is not configured."));
	});

	services.AddHttpClient(Common.Constants.TransationServiceAuthClient, config =>
	{
		config.BaseAddress = new Uri(context.Configuration[$"{nameof(Settings)}:{nameof(Settings.TSAuthApiSettings)}:{nameof(Settings.TSAuthApiSettings.ApiEndpoint)}"]
			?? throw new InvalidOperationException("TSAuthApiSettings.ApiEndpoint is not configured."));
	});
})
.Build();

host.Run();
