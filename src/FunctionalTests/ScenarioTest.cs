using AggregatorIntegrator.Contracts;
using API;
using API.Models;
using Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Persistance;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using API;
using API.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using PoS;
using PoS.OHEICS;
using PoS.OHEICS.Security;
using WireMock;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using WireMock.Util;
using Xunit;
using Startup = WorkflowHost.Startup;

namespace FunctionalTests
{
    public class ScenarioTest : WebApplicationFactory<Program>
    {
        private readonly WebApplicationFactory<Program> _apiFactory;
        private readonly WebApplicationFactory<WorkflowHost.Program> _workflowFactory;
        private readonly Repository _repository;

        public ScenarioTest()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .Build();
            var settings = config.GetSection("Settings").Get<Settings>();

            IOptions<Settings> appSettingsOptions = Options.Create(settings);

            var projectDir = Directory.GetCurrentDirectory();
            var configPath = Path.Combine(projectDir, "appsettings.json");

            _apiFactory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, conf) =>
                {
                    conf.AddJsonFile(configPath);
                });
            });

            _repository = new Repository(appSettingsOptions);

            _workflowFactory = new WebApplicationFactory<WorkflowHost.Program>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, conf) =>
                {
                    conf.AddJsonFile(configPath);
                });
            });
        }

        [Fact]
        public async Task RunTest()
        {
            var id = Guid.NewGuid().ToString();
            var content = new StringContent(MrDOrder(id), UTF8Encoding.UTF8, "application/json");
            var client = _apiFactory.CreateClient();
            var workflowHostClient = _workflowFactory.CreateClient();

            var server = WireMockServer.Start(5943);
            server.Given(Request.Create()
                                .WithPath("/UIServices/SecurityServiceREST.svc/json/startsession")
                                .UsingPost())
                        .RespondWith(Response
                                            .Create()
                                            .WithBody(Mocks.PoS.Responses.StartSessionResponse)
                                            .WithStatusCode(200));


            var response = await client
                .GetAsync("/health");

            var byteArray = Encoding.ASCII.GetBytes("user:password");
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

            var createOrder = await client
                .PostAsync("/MrD", content);

            Assert.True(response.IsSuccessStatusCode);
            Assert.True(createOrder.IsSuccessStatusCode);

            var status = OrderStatus.SentToPoS.ToString();
            while(status == OrderStatus.SentToPoS.ToString())
            {
                await Task.Delay(1000);
                var order = await _repository.Get(id).ConfigureAwait(false);
                status = order.Status ?? status;
            }

            Assert.NotEqual(OrderStatus.FailedSentToPoS.ToString(), status);
            Assert.Equal(OrderStatus.SentToPoS.ToString(), status);
        }

        string MrDOrder(string id)
        {
            var mrDOrderRequest = new MrDOrderRequest
            {
                Id = id,
                Items = new List<MrDItem> { },
                Notes = "",
                NotificationEndpoint = new Uri("http://test"),
                StoreId = "",
                Total = 0,
                Type = ""
            };

            return JsonConvert.SerializeObject(mrDOrderRequest);
        }
    }
}
