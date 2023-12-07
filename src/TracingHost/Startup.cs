using Azure.Data.Tables;
using Common;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Persistence;

namespace TracingHost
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
			services.AddSingleton<TableServiceClient>(client =>
			{
				return new TableServiceClient(Configuration["Settings:StorageConnectionString"]);
			});
			services.AddSingleton<Repository>();
		}

		// This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
		public void Configure(IApplicationBuilder app, IWebHostEnvironment env, TelemetryConfiguration configuration)
		{
			if (env.IsDevelopment())
			{
				//configuration.DisableTelemetry = true;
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
