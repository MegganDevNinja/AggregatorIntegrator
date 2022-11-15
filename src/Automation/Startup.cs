using System;
using Automation;
using Common;
using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: FunctionsStartup(typeof(Startup))]
namespace Automation
{
	internal class Startup : FunctionsStartup
	{
		public override void ConfigureAppConfiguration(IFunctionsConfigurationBuilder builder)
		{
			string appConfiguration = Environment.GetEnvironmentVariable("AppConfigurationConnectionString");
			builder.ConfigurationBuilder.AddAzureAppConfiguration(appConfiguration);
		}
		public override void Configure(IFunctionsHostBuilder builder)
		{
			builder.Services.AddOptions<MenuGenerationSettings>().Configure<IConfiguration>((options, configuration) =>
			{
				configuration.GetSection(nameof(MenuGenerationSettings)).Bind(options);
			});

			builder.Services.AddAzureAppConfiguration();
			builder.Services.AddApplicationInsightsTelemetry();
		}
	}
}
