using System;
using System.Reflection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using Common;
using Microsoft.Extensions.Configuration;
using WorkflowHost;

namespace FunctionalTests
{
    public class ApiFactory<TStartup> : WebApplicationFactory<TStartup> where TStartup : class
    {

        protected override IHostBuilder CreateHostBuilder()
        {
            var builder = base.CreateHostBuilder();
            var projectDir = Directory.GetCurrentDirectory();
            var configPath = Path.Combine(projectDir, "appsettings.json");

            builder.ConfigureHostConfiguration(x => x.AddJsonFile(configPath));

            return builder;
        }

        protected override IHost CreateHost(IHostBuilder builder)
        {
            var x = builder;
            
            return base.CreateHost(builder);
        }

        protected override IWebHostBuilder CreateWebHostBuilder()
        {
            var builder = base.CreateWebHostBuilder();
            var projectDir = Directory.GetCurrentDirectory();
            var configPath = Path.Combine(projectDir, "appsettings.json");

            builder.ConfigureAppConfiguration(x => x.AddJsonFile(configPath));

            return builder;
        }
    }
}
