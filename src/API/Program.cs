using System;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Blue.Contracts.Events;
using Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Azure.Cosmos.Table;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.ApplicationInsights;
using NServiceBus;
using NServiceBus.Features;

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
                    var connectionString = context.Configuration.GetSection($"{nameof(Settings)}:{nameof(Settings.StorageConnectionString)}").Value;
                    var account = CloudStorageAccount.Parse(connectionString);

                    var endpointConfiguration = new EndpointConfiguration(Constants.SenderEndpointName);
                    var transport = endpointConfiguration.UseTransport<AzureStorageQueueTransport>();
                    var persistence = endpointConfiguration.UsePersistence<AzureTablePersistence>();

                    endpointConfiguration.UseSerialization<NewtonsoftSerializer>();
                    endpointConfiguration.DisableFeature<TimeoutManager>();
                    endpointConfiguration.SendOnly();

                    transport.UseQueueServiceClient(new QueueServiceClient(connectionString));
                    transport.UseCloudTableClient(new CloudTableClient(account.TableStorageUri, account.Credentials));
                    transport.UseBlobServiceClient(new BlobServiceClient(connectionString));
                    transport.Routing().RouteToEndpoint(typeof(OrderReceived).Assembly, Constants.EndpointName);

                    persistence.ConnectionString(connectionString);
                    persistence.DefaultTable(nameof(CloudTable));

                    return endpointConfiguration;
                })
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                })
                .ConfigureLogging((context, builder) =>
                {
                    var instrumentationkey = context.Configuration.GetSection("APPINSIGHTS:INSTRUMENTATIONKEY").Value;
                    if (instrumentationkey == null)
                    {
                        instrumentationkey = Environment.GetEnvironmentVariable("APPINSIGHTS_INSTRUMENTATIONKEY");
                    }

                    builder.AddApplicationInsights(instrumentationkey);
                })
            ;
    }
}
