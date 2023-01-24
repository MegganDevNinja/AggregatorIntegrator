using System;
using AggregatorIntegrator.Contracts.Commands;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Common;
using Microsoft.Azure;
using Azure.Data.Tables;
using Azure.Data.AppConfiguration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Monitoring.Contracts;
using NServiceBus;
using UberEats.Contracts.Commands;

namespace API
{
	public class Program
	{
		public static void Main(string[] args)
		{
			CreateHostBuilder(args).Build().Run();
		}

		public static IHostBuilder CreateHostBuilder(string[] args) =>
			Host.CreateDefaultBuilder(args)
				.UseNServiceBus(context =>
				{
					var connectionString = context.Configuration
						.GetSection($"{nameof(Settings)}:{nameof(Settings.StorageConnectionString)}").Value;

					var endpointConfiguration = new EndpointConfiguration(Constants.Endpoints.SenderEndpointName);

					var transport = new AzureStorageQueueTransport(new QueueServiceClient(connectionString), new BlobServiceClient(connectionString), new TableServiceClient(connectionString));
					transport.DelayedDelivery.DelayedDeliveryPoisonQueue = "PoisonQueue";
					endpointConfiguration.UseTransport(transport);

					var recoverability = endpointConfiguration.Recoverability();

					recoverability.Immediate(settings =>
					{
						settings.NumberOfRetries(0);
					});
					recoverability.Delayed(settings =>
					{
						settings.NumberOfRetries(0);
					});

					var routing = endpointConfiguration.UseTransport(transport);


					var persistence = endpointConfiguration.UsePersistence<AzureTablePersistence>();

					endpointConfiguration.UseSerialization<NewtonsoftJsonSerializer>();
					endpointConfiguration.SendOnly();



					routing.RouteToEndpoint(typeof(PlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					routing.RouteToEndpoint(typeof(UberEatsPlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					routing.RouteToEndpoint(typeof(LogItem).Assembly, Constants.Endpoints.OrderProcessor);

					persistence.ConnectionString(connectionString);
					persistence.DefaultTable(Constants.NServiceBusOrdersTable);

					return endpointConfiguration;
				})
				.ConfigureLogging((context, builder) =>
				{
					var instrumentationKey =
						context.Configuration.GetSection("ApplicationInsights:ConnectionString").Value ??
						Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING");

					builder.AddApplicationInsights(instrumentationKey);
				})
				.ConfigureWebHostDefaults(webBuilder =>
				{
					webBuilder.ConfigureAppConfiguration(config =>
					{
						IConfiguration settings = config.Build();

						if (settings["AppConfigurationConnectionString"] is not null)
						{
							config.AddAzureAppConfiguration(options =>
							{
								options.Connect(settings["AppConfigurationConnectionString"])
								.ConfigureRefresh(refreshOptions =>
								{
									refreshOptions.Register("SentinalVersion", refreshAll: true);
								}).ConfigureKeyVault(kv =>
								{

									kv.SetCredential(new DefaultAzureCredential(new DefaultAzureCredentialOptions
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
							});
						}
					});

					webBuilder.UseStartup<Startup>();
				});
	}
}
