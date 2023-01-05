using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Common;
using Microsoft.AspNetCore.Hosting;
using Azure.Data.AppConfiguration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NServiceBus;
using NServiceBus.Features;
using System;
using Bolt.Contracts.Commands;
using MrD.Contracts.Commands;
using PoS.Contracts.Commands;
using UberEats.Contracts.Commands;
using Microsoft.Extensions.Configuration;
using Azure.Identity;
using Azure.Data.Tables;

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
                    

                    var endpointConfiguration = new EndpointConfiguration(Constants.Endpoints.OrderProcessor);
					endpointConfiguration.LimitMessageProcessingConcurrencyTo(1);


					var transport = endpointConfiguration.UseTransport<AzureStorageQueueTransport>(new QueueServiceClient(connectionString), new BlobServiceClient(connectionString), new TableServiceClient(connectionString));
					transport.MessageInvisibleTime(TimeSpan.FromSeconds(120));
					
                    var persistence = endpointConfiguration.UsePersistence<AzureTablePersistence>();
				
					endpointConfiguration.UseSerialization<NewtonsoftJsonSerializer>();

                    var recoverability = endpointConfiguration.Recoverability();

                    recoverability.Immediate(settings =>
                    {
						settings.NumberOfRetries(0);
                    });
                    recoverability.Delayed(settings =>
                    {
	                    settings.NumberOfRetries(1);
                    });

                    transport.Routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(BoltPlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(GetUberEatsOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(PlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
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
					webBuilder.ConfigureAppConfiguration(config => {
						IConfiguration settings = config.Build();

						config.AddAzureAppConfiguration(options => {
							options.Connect(settings["AppConfigurationConnectionString"])
							.ConfigureRefresh(refreshOptions => {
								refreshOptions.Register("SentinalVersion", refreshAll: true);
							}).ConfigureKeyVault(kv => {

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

					});

					webBuilder.UseStartup<Startup>();
                });
    }
}
