using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Persistence;

namespace Functional.Tests
{
    public static class TestFactories
    {
        public static WebApplicationFactory<T> WebApplicationWithTestConfig<T>() where T : class
        {
            var projectDir = Directory.GetCurrentDirectory();
            var configPath = Path.Combine(projectDir, "appsettings.json");

            return new WebApplicationFactory<T>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, conf) => { conf.AddJsonFile(configPath); });
            });
        }

        public static Repository CreateTestRepository()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .Build();
            var settings = config.GetSection("Settings").Get<Settings>();

            IOptions<Settings> appSettingsOptions = Options.Create(settings);

            return new Repository(appSettingsOptions);
        }

        public static HttpClient WithBasicAuthentication(this HttpClient client)
        {
            var byteArray = Encoding.ASCII.GetBytes("user:password");
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

            return client;
        }

        public static StringContent CreateStringContent<T>(this T input) where T : class
        {
            return new StringContent(JsonSerializer.Serialize(input), Encoding.UTF8, "application/json");
        }
    }

}
