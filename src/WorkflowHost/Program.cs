using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Azure.Cosmos.Table;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NServiceBus;
using NServiceBus.Features;
using System;
using Bolt.Contracts.Commands;
using MrD.Contracts.Commands;
using PoS.Contracts.Commands;
using UberEats.Contracts.Commands;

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
                    var account = CloudStorageAccount.Parse(connectionString);

                    var endpointConfiguration = new EndpointConfiguration(Constants.Endpoints.OrderProcessor);
                    var transport = endpointConfiguration.UseTransport<AzureStorageQueueTransport>();
                    var persistence = endpointConfiguration.UsePersistence<AzureTablePersistence>();

					endpointConfiguration.UseSerialization<NewtonsoftSerializer>();
                    endpointConfiguration.DisableFeature<TimeoutManager>();

                    var recoverability = endpointConfiguration.Recoverability();

                    recoverability.Immediate(settings =>
                    {
						settings.NumberOfRetries(1);
                    });
                    recoverability.Delayed(settings =>
                    {
	                    settings.NumberOfRetries(1);
                    });

                    transport.UseQueueServiceClient(new QueueServiceClient(connectionString));
                    transport.UseCloudTableClient(new CloudTableClient(account.TableStorageUri, account.Credentials));
                    transport.UseBlobServiceClient(new BlobServiceClient(connectionString));

                    transport.Routing().RouteToEndpoint(typeof(MrDPlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(BoltPlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(GetUberEatsOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(PlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(AggregatorIntegrator.Contracts.Commands.PlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);

					persistence.ConnectionString(connectionString);
                    persistence.DefaultTable(nameof(CloudTable));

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
                    webBuilder.UseStartup<Startup>();
                });
    }
}
