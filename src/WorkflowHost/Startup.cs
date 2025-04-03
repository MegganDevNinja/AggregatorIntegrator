using System;
using AggregatorIntegrator;
using Azure.Data.Tables;
using Common;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Persistence;
using PoS;
using PoS.TransactionServices;
using TransactionServices;

namespace WorkflowHost
{
	public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.Configure<Settings>(Configuration.GetSection(nameof(Settings)));
            services.AddApplicationInsightsTelemetry(options =>
            {
	            options.EnableAdaptiveSampling = false;
                options.EnableRequestTrackingTelemetryModule = true;			
            });
            services.AddHealthChecks()
                .AddAzureQueueStorage(Configuration[$"{nameof(Settings)}:{nameof(Settings.StorageConnectionString)}"]);
            services.AddControllers();
			

            services.AddHttpClient(Constants.OHEICSClient, config =>
            {
                config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Settings.OheicsSettings)}:{nameof(Settings.OheicsSettings.ApiEndpoint)}"]);
			});
			services.AddHttpClient(Common.Constants.TransactionServiceClient, config =>
			{
				config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Settings.TSApiSettings)}:{nameof(Settings.TSApiSettings.ApiEndpoint)}"]);
			});

			services.AddHttpClient(Common.Constants.TransationServiceAuthClient, config =>
			{
				config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Settings.TSAuthApiSettings)}:{nameof(Settings.TSAuthApiSettings.ApiEndpoint)}"]);
			});
			services.AddSingleton<ITelemetryInitializer, OperationCorrelationTelemetryInitializer>();
			services.AddTransient<OHEICSService>();
			services.AddSingleton<TableServiceClient>(client =>
			{
				return new TableServiceClient(Configuration["Settings:StorageConnectionString"]);
			});
			services.AddSingleton<Repository>();
			services.AddTransient<TransactionService>();
			services.AddHostedService<TokenService>();
			services.AddMemoryCache();
			services.AddSingleton(typeof(ICacheService), typeof(CacheService));
			services.AddSingleton<ITokenService, TokenService>();
			services.AddSingleton<IBlobClientService, BlobClientService>();
			services.AddSingleton<ITSAuthenticationService, TSAuthenticationService>();
			services.AddSingleton<TSSignInService>();
			services.AddSingleton(typeof(iOrderLogger),typeof(OrderLogging));
		}

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, TelemetryConfiguration configuration)
        {
            if (env.IsDevelopment())
            {
				app.UseDeveloperExceptionPage();
            }

            var builder = configuration.DefaultTelemetrySink.TelemetryProcessorChainBuilder;
            builder.UseAdaptiveSampling(15, "Event;Trace");
            builder.Build();

			app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHealthChecks("/health");
            });
        }
    }
}
