using System;
using AggregatorIntegrator.Contracts.Commands;
using Azure.Data.AppConfiguration;
using Azure.Data.Tables;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Common;
using Kiosk.Contracts.Commands;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MrD.Contracts.Commands;
using NServiceBus;
using Tracing.Contracts;
using UberEats.Contracts.Commands;
using static CSharpFunctionalExtensions.Result;

namespace WorkflowHost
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

					var queueSettings = new QueueSettings();
					context.Configuration.GetSection("Setting:QueueSettings").Bind(queueSettings);

					var endpointConfiguration = new EndpointConfiguration(Constants.Endpoints.OrderProcessor);

					endpointConfiguration.LimitMessageProcessingConcurrencyTo(15);

					var transport = endpointConfiguration.UseTransport<AzureStorageQueueTransport>(new QueueServiceClient(connectionString), new BlobServiceClient(connectionString), new TableServiceClient(connectionString));
					
					//Needs to be 2 minutes to give oheics time to finish processing
					transport.MessageInvisibleTime(TimeSpan.FromMinutes(2));
					transport.DelayedDelivery().UseTableName($"{Constants.Endpoints.OrderProcessor.ToLower()}delay");
					transport.MaximumWaitTimeWhenIdle(TimeSpan.FromSeconds(60));

					var persistence = endpointConfiguration.UsePersistence<AzureTablePersistence>();

					endpointConfiguration.UseSerialization<NewtonsoftJsonSerializer>();

					var recoverability = endpointConfiguration.Recoverability();

					recoverability.Immediate(settings =>
					{
						settings.NumberOfRetries(0);
					});
					recoverability.Delayed(settings =>
					{
						settings.NumberOfRetries(2);
						settings.TimeIncrease(TimeSpan.FromSeconds(5));
					});


					transport.Routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, Constants.Endpoints.MrDProcessor);
					transport.Routing().RouteToEndpoint(typeof(UberPlaceOrder).Assembly, Constants.Endpoints.UberEatsProcessor);
					transport.Routing().RouteToEndpoint(typeof(LogItem).Assembly, Constants.Endpoints.Tracing);
					transport.Routing().RouteToEndpoint(typeof(PlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(PoS.Contracts.Commands.PrepareOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(KioskPlaceOrder).Assembly, Constants.Endpoints.KioskProcessor);

					persistence.ConnectionString(connectionString);
					persistence.DefaultTable(Constants.NServiceBusOrdersTable);

					endpointConfiguration.SendFailedMessagesTo(queueSettings.Error);
					endpointConfiguration.AuditProcessedMessagesTo(queueSettings.Audit);
					endpointConfiguration.AuditSagaStateChanges(queueSettings.Audit);

					var metrics = endpointConfiguration.EnableMetrics();

					metrics.SendMetricDataToServiceControl(
						serviceControlMetricsAddress: queueSettings.Monitoring,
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
