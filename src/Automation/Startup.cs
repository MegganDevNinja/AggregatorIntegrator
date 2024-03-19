using System;
using Automation;
using Azure.Data.Tables;
using Azure.Identity;
using Azure.ResourceManager;
using Common;
using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MrD;
using Persistence;
using PoS;
using UberEats;
using Utilities;

[assembly: FunctionsStartup(typeof(Startup))]
namespace Automation
{
	internal class Startup : FunctionsStartup
	{
		public override void ConfigureAppConfiguration(IFunctionsConfigurationBuilder builder)
		{
			string appConfiguration = Environment.GetEnvironmentVariable("AppConfigurationConnectionString");
			builder.ConfigurationBuilder.AddAzureAppConfiguration(config =>
			{
				config.Connect(appConfiguration);
				config.ConfigureKeyVault(kv => { kv.SetCredential(new DefaultAzureCredential()); });
			});
		}
		public override void Configure(IFunctionsHostBuilder builder)
		{
			builder.Services.AddTransient<OHEICSService>();
			builder.Services.AddTransient<LookupDataGenerator>();
			builder.Services.AddTransient<MrDMenuGenerator>();
			builder.Services.AddTransient<UberMenuGenerator>();
			builder.Services.AddTransient<Repository>();
			builder.Services.AddMemoryCache();
			builder.Services.AddSingleton(typeof(ICacheService), typeof(CacheService));
			builder.Services.AddTransient<UberService>();
			builder.Services.AddTransient<MrDRSSPService>();
			builder.Services.AddTransient<BlobStorageClient>();
			builder.Services.AddTransient<MenuExporter>();
			builder.Services.AddTransient<SharepointImageUploader>();


			builder.Services.AddSingleton(serviceProvider =>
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

			builder.Services.AddTransient(typeof(IQueueLengthService), typeof(QueueLengthService));
			builder.Services.AddTransient(typeof(IAutoScaleService), typeof(AutoScaleService));

			builder.Services.AddOptions<MenuGenerationSettings>().Configure<IConfiguration>((options, configuration) =>
			{
				configuration.GetSection(nameof(MenuGenerationSettings)).Bind(options);
			});
			builder.Services.AddOptions<Settings>().Configure<IConfiguration>((options, configuration) =>
			{
				configuration.GetSection(nameof(Settings)).Bind(options);
			});
			builder.Services.AddSingleton<TableServiceClient>(client =>
			{
				return new TableServiceClient(builder.GetContext().Configuration["Settings:StorageConnectionString"]);
			});
			builder.Services.AddOptions<AzureCredentials>().Configure<IConfiguration>((options, configuration) =>
			{
				configuration.GetSection(nameof(AzureCredentials)).Bind(options);
			});

			builder.Services.AddAzureAppConfiguration();
			builder.Services.AddApplicationInsightsTelemetry();

			builder.Services.AddHttpClient(Common.Constants.OHEICSClient, config =>
			{
				var settings = new Settings();
				builder.GetContext().Configuration.Bind(nameof(Settings), settings);
				config.BaseAddress = new Uri(settings.OheicsSettings.ApiEndpoint);
			});

			builder.Services.AddHttpClient(Common.Constants.MrDRSSPClient, config =>
			{
				var settings = new MenuGenerationSettings();
				builder.GetContext().Configuration.Bind(nameof(MenuGenerationSettings), settings);
				config.BaseAddress = new Uri(settings.MrD.Api.ApiEndpoint);
			});

			builder.Services.AddHttpClient(Common.Constants.UberEatsClient, config =>
			{
				var settings = new Settings();
				builder.GetContext().Configuration.Bind(nameof(Settings), settings);
				config.BaseAddress = new Uri(settings.UberEatsApiSettings.ApiEndpoint);
			});

			builder.Services.AddHttpClient(Common.Constants.UberEatsLogin, config =>
			{
				var settings = new Settings();
				builder.GetContext().Configuration.Bind(nameof(Settings), settings);
				config.BaseAddress = new Uri(settings.UberEatsLoginSettings.ApiEndpoint);
			});
		}
	}
}
