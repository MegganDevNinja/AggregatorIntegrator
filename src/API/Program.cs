using System;
using AggregatorIntegrator.Contracts.Commands;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Azure.Cosmos.Table;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Monitoring.Contracts;
using NServiceBus;
using NServiceBus.Features;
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
                    var account = CloudStorageAccount.Parse(connectionString);

                    var endpointConfiguration = new EndpointConfiguration(Constants.Endpoints.SenderEndpointName);
					endpointConfiguration.SendOnly();
                    
					var transport = endpointConfiguration.UseTransport<AzureStorageQueueTransport>();

					var persistence = endpointConfiguration.UsePersistence<AzureTablePersistence>();

                    endpointConfiguration.UseSerialization<NewtonsoftSerializer>();
                    endpointConfiguration.DisableFeature<TimeoutManager>();
                    endpointConfiguration.SendOnly();

                    transport.UseQueueServiceClient(new QueueServiceClient(connectionString));
                    transport.UseCloudTableClient(new CloudTableClient(account.TableStorageUri, account.Credentials));
                    transport.UseBlobServiceClient(new BlobServiceClient(connectionString));

                    transport.Routing().RouteToEndpoint(typeof(PlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(UberEatsPlaceOrder).Assembly, Constants.Endpoints.OrderProcessor);
					transport.Routing().RouteToEndpoint(typeof(LogItem).Assembly, Constants.Endpoints.OrderProcessor);

                    persistence.ConnectionString(connectionString);
                    persistence.DefaultTable(nameof(CloudTable));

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
                    webBuilder.UseStartup<Startup>();
                });
    }
}
