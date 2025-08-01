using System;
using System.Threading;
using AggregatorIntegrator.Contracts;
using API.Authentication;
using OrderRouting;
using Azure.Data.Tables;
using Common;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.FeatureManagement;
using Microsoft.OpenApi.Models;
using MrD;
using Persistence;
using PoS;
using PoS.TransactionServices;
using TransactionServices;
using UberEats;
using Utilities;
using Microsoft.AspNetCore.ResponseCompression;
using System.IO.Compression;
using Kiosk;
using API.Service;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Linq;
using Utilities.Services;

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

			services.AddHttpClient(Common.Constants.OHEICSClient, config =>
			{
				config.BaseAddress = new Uri("https://bksa-oheics-sws.oracleindustry.com");
			});

			services.AddHttpClient(Common.Constants.TransactionServiceClient, config =>
			{
				config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Settings.TSApiSettings)}:{nameof(Settings.TSApiSettings.ApiEndpoint)}"]);
			});

			services.AddHttpClient(Common.Constants.TransationServiceAuthClient, config =>
			{
				config.BaseAddress = new Uri(Configuration[$"{nameof(Settings)}:{nameof(Settings.TSAuthApiSettings)}:{nameof(Settings.TSAuthApiSettings.ApiEndpoint)}"]);
			});

			services.AddSingleton<TableServiceClient>(client =>
			{
				return new TableServiceClient(Configuration["Settings:StorageConnectionString"]);
			});
			services.AddFeatureManagement(Configuration);
			services.AddScoped<Repository>();
			services.AddTransient<OHEICSService>();
			services.AddTransient<BlobStorageClient>();
			services.AddTransient<UberMenuGenerator>();
			services.AddTransient<UberService>();
			services.AddTransient<MrDMenuGenerator>();
			services.AddTransient<MrDRSSPService>();
			services.AddScoped<OrderProcessOrchestrator>();
			services.AddTransient<TransactionService>();
			services.AddTransient<TransactionServicesKioskMenuGenerator>();
			services.AddTransient<OrderValidationAndRetryService>();
			services.AddHostedService<TokenService>();
			services.AddMemoryCache();
			services.AddSingleton(typeof(ICacheService), typeof(CacheService));
			services.AddSingleton<ITokenService, TokenService>();
			services.AddSingleton<IBlobClientService, BlobClientService>();
			services.AddSingleton<IBlobClientFactory, BlobClientFactory>();
			services.AddSingleton<ITSAuthenticationService, TSAuthenticationService>();
			services.AddSingleton<TSSignInService>();
			services.AddTransient<Settings>();
			services.AddSingleton<ITSMenuBuilder, TSMenuBuilder>();
			services.AddTransient<IMenuGeneratorBuilder, MenuGeneratorBuilder>();


			services.AddControllers();
            services.AddHealthChecks()
                .AddAzureQueueStorage(Configuration[$"{nameof(Settings)}:{nameof(Settings.StorageConnectionString)}"]);

            services.AddAuthentication("BasicAuthentication")
                .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>("BasicAuthentication", null);


            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "API", Version = "v1" });
				c.DocumentFilter<FilterSwaggerEndpoints>();
            });

			services.AddResponseCompression(options =>
			{
				options.EnableForHttps = true; // Enable compression for HTTPS
				options.Providers.Add<GzipCompressionProvider>();
			});

			services.Configure<GzipCompressionProviderOptions>(options =>
			{
				options.Level = CompressionLevel.Fastest; // Set the compression level
			});
		}
		
        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
		public void Configure(IApplicationBuilder app, IWebHostEnvironment env, TelemetryConfiguration configuration)
        {
			if (env.IsDevelopment())
			{
				configuration.DisableTelemetry = true;

				app.UseDeveloperExceptionPage();
			}

			app.UseSwagger();
			app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "API v1"));

		
			var builder = configuration.DefaultTelemetrySink.TelemetryProcessorChainBuilder;
            builder.UseAdaptiveSampling(10, "Event");
            builder.Build();

			app.UseResponseCompression();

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
