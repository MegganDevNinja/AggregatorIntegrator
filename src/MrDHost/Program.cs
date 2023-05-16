using System;
using AggregatorIntegrator.Contracts.Events;
using Azure.Data.AppConfiguration;
using Azure.Data.Tables;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MrD.Contracts.Commands;
using NServiceBus;

namespace MrDHost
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
					var connectionString = context.Configuration.GetSection($"{nameof(Settings)}:{nameof(Settings.StorageConnectionString)}").Value;


					var endpointConfiguration = new EndpointConfiguration(Constants.Endpoints.MrDProcessor);
					//endpointConfiguration.LimitMessageProcessingConcurrencyTo(1);


					var transport = endpointConfiguration.UseTransport<AzureStorageQueueTransport>(new QueueServiceClient(connectionString), new BlobServiceClient(connectionString), new TableServiceClient(connectionString));
					transport.MessageInvisibleTime(TimeSpan.FromSeconds(60));
					transport.DelayedDelivery().UseTableName($"{Constants.Endpoints.MrDProcessor.ToLower()}delay");

					var persistence = endpointConfiguration.UsePersistence<AzureTablePersistence>();

					endpointConfiguration.UseSerialization<NewtonsoftJsonSerializer>();

					var autoSubscribe = endpointConfiguration.AutoSubscribe();
					autoSubscribe.DisableFor(typeof(OrderDeclined));
					autoSubscribe.DisableFor(typeof(OrderCompleted));
					autoSubscribe.DisableFor(typeof(OrderConfirmed));
					autoSubscribe.DisableFor(typeof(OrderConfirmedFailed));
					autoSubscribe.DisableFor(typeof(OrderDeclinedFailed));
					autoSubscribe.DisableFor(typeof(OrderPlaced));
					autoSubscribe.DisableFor(typeof(OrderTimedOut));

					var recoverability = endpointConfiguration.Recoverability();

					recoverability.Immediate(settings =>
					{
						settings.NumberOfRetries(5);
					});
					recoverability.Delayed(settings =>
					{
						settings.NumberOfRetries(5);
					});

					transport.Routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, Constants.Endpoints.MrDProcessor);
					transport.Routing().RouteToEndpoint(typeof(AggregatorIntegrator.Contracts.Commands.PlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);

					persistence.ConnectionString(connectionString);
					persistence.DefaultTable(Constants.NServiceBusOrdersTable);

					endpointConfiguration.SendFailedMessagesTo(Constants.ErrorQueueName);
					endpointConfiguration.AuditProcessedMessagesTo(Constants.AuditQueueName);
					endpointConfiguration.AuditSagaStateChanges(Constants.AuditQueueName);

					var metrics = endpointConfiguration.EnableMetrics();

					metrics.SendMetricDataToServiceControl(
						serviceControlMetricsAddress: Constants.MetricsQueueName,
						interval: TimeSpan.FromSeconds(10));

					return endpointConfiguration;
				})
				.ConfigureLogging((context, builder) =>
				{
					var instrumentationKey = context.Configuration.GetSection("ApplicationInsights:ConnectionString").Value ??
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
