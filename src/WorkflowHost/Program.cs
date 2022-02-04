using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Bolt.Contracts.Events;
using Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Azure.Cosmos.Table;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MrD.Contracts.Events;
using NServiceBus;
using NServiceBus.Features;
using PoS.Contracts.Commands;
using System;
using UberEats.Contracts.Commands;
using UberEats.Contracts.Events;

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

                    var endpointConfiguration = new EndpointConfiguration(Constants.EndpointName);
                    var transport = endpointConfiguration.UseTransport<AzureStorageQueueTransport>();
                    var persistence = endpointConfiguration.UsePersistence<AzureTablePersistence>();

                    endpointConfiguration.UseSerialization<NewtonsoftSerializer>();
                    endpointConfiguration.DisableFeature<TimeoutManager>();

                    transport.UseQueueServiceClient(new QueueServiceClient(connectionString));
                    transport.UseCloudTableClient(new CloudTableClient(account.TableStorageUri, account.Credentials));
                    transport.UseBlobServiceClient(new BlobServiceClient(connectionString));

                    transport.Routing().RouteToEndpoint(typeof(CreateOrder).Assembly, Constants.EndpointName);
                    transport.Routing().RouteToEndpoint(typeof(MrDOrderReceived).Assembly, Constants.EndpointName);
                    transport.Routing().RouteToEndpoint(typeof(UberEatsPlaceOrder).Assembly, Constants.EndpointName);
                    transport.Routing().RouteToEndpoint(typeof(BoltOrderReceived).Assembly, Constants.EndpointName);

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
