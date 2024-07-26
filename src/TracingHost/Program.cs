using System;
using Azure.Data.Tables;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NServiceBus;
using Tracing.Contracts;

namespace TracingHost
{
	public class Program
	{
		public static void Main(string[] args)
		{
			CreateHostBuilder(args)
				.Build()
				.Run();
		}

		public static IHostBuilder CreateHostBuilder(string[] args) =>
			Host.CreateDefaultBuilder(args)
				.UseNServiceBus(context =>
				{
					var connectionString = context.Configuration.GetSection($"{nameof(Settings)}:{nameof(Settings.StorageConnectionString)}").Value;

					var endpointConfiguration = new EndpointConfiguration(Constants.Endpoints.Tracing);

					var queueSettings = new QueueSettings();
					context.Configuration.GetSection("Setting:QueueSettings").Bind(queueSettings);

					var transport = endpointConfiguration.UseTransport<AzureStorageQueueTransport>(new QueueServiceClient(connectionString), new BlobServiceClient(connectionString), new TableServiceClient(connectionString));
					transport.MessageInvisibleTime(TimeSpan.FromSeconds(60));
					transport.DelayedDelivery().UseTableName($"{Constants.Endpoints.Tracing.ToLower()}delay");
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
					});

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
