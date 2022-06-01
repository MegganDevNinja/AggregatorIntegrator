using Bolt;
using Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Persistence;
using PoS;
using System;
using Microsoft.ApplicationInsights.Extensibility;
using MrD;
using UberEats;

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
            services.AddHttpClient(Constants.MrDClient, config =>
            {
                config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Constants.MrDClient)}"]);
            });
            services.AddHttpClient(Constants.OHEICSClient, config =>
            {
                config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Constants.OHEICSClient)}"]);
            });
            services.AddHttpClient(Constants.UberEatsClient, config =>
            {
                config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Constants.UberEatsClient)}"]);
            });
            services.AddHttpClient(Constants.UberEatsLogin, config =>
            {
                config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Constants.UberEatsLogin)}"]);
            });
            services.AddHttpClient(Constants.BoltClient, config =>
            {
                config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Constants.BoltClient)}"]);
            });
            services.AddTransient<OHEICSService>();
            services.AddTransient<MrDService>();
            services.AddScoped<UberEatsService>();
            services.AddScoped<BoltService>();
            services.AddSingleton<Repository>();
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, TelemetryConfiguration configuration)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            var builder = configuration.DefaultTelemetrySink.TelemetryProcessorChainBuilder;
            builder.UseAdaptiveSampling(10, "Events");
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
