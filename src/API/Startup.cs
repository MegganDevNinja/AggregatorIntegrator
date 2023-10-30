using System;
using API.Authentication;
using Common;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using Persistence;
using PoS;
using Utilities;

namespace API
{
	public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public virtual void ConfigureServices(IServiceCollection services)
		{

			services.Configure<Settings>(Configuration.GetSection(nameof(Settings)));
			services.Configure<MenuGenerationSettings>(Configuration.GetSection("MenuGenerationSettings"));
			services.AddApplicationInsightsTelemetry(options =>
            {
	            options.EnableAdaptiveSampling = false;
                options.EnableRequestTrackingTelemetryModule = true;
            });

			services.AddHttpClient(Common.Constants.MrDRSSPClient, config =>
			{
				var settings = new MenuGenerationSettings();
				Configuration.Bind(nameof(MenuGenerationSettings), settings);
				config.BaseAddress = new Uri(settings.MrD.Api.ApiEndpoint);
			});

			services.AddHttpClient(Common.Constants.MrDRSSPMenuClient, config =>
			{
				config.BaseAddress = new Uri("https://api.pp.mrd.com");
			});

			services.AddHttpClient(Common.Constants.UberEatsClient, config =>
			{
				config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Settings.UberEatsApiSettings)}:{nameof(Settings.UberEatsApiSettings.ApiEndpoint)}"]);
			});
			services.AddHttpClient(Common.Constants.UberEatsLogin, config =>
			{
				config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Settings.UberEatsLoginSettings)}:{nameof(Settings.UberEatsLoginSettings.ApiEndpoint)}"]);
			});

			services.AddHttpClient(Common.Constants.OHEICSClient, config =>
			{
				config.BaseAddress = new Uri("https://bksa-oheics-sws.oracleindustry.com");
			});


			services.AddScoped<Repository>();
			services.AddTransient<KioskMenuGenerator>();
			services.AddTransient<OHEICSService>();
			services.AddTransient<BlobStorageClient>();

			services.AddControllers();
            services.AddHealthChecks()
                .AddAzureQueueStorage(Configuration[$"{nameof(Settings)}:{nameof(Settings.StorageConnectionString)}"]);

            services.AddAuthentication("BasicAuthentication")
                .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>("BasicAuthentication", null);

            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "API", Version = "v1" });
            });
        }
		
        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
		public void Configure(IApplicationBuilder app, IWebHostEnvironment env, TelemetryConfiguration configuration)
        {
            if (env.IsDevelopment())
            {
				configuration.DisableTelemetry = true;

				app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "API v1"));
            }

            var builder = configuration.DefaultTelemetrySink.TelemetryProcessorChainBuilder;
            builder.UseAdaptiveSampling(10, "Event");
            builder.Build();

			app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

			app.Use((context, next) =>
			{
				context.Request.EnableBuffering();
				return next();
			});

			app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHealthChecks("/health");
            });
        }
    }
}
