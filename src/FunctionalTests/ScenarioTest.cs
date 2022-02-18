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
    public class ScenarioTest : IClassFixture<WebApplicationFactory<Program>>
    {
        private WebApplicationFactory<Program> _apiFactory;
        private WebApplicationFactory<WorkflowHost.Program> _workflowFactory;

        public ScenarioTest(WebApplicationFactory<Program> apiFactory)
        {
            _apiFactory = apiFactory;

            var projectDir = Directory.GetCurrentDirectory();
            var configPath = Path.Combine(projectDir, "appsettings.json");

            _workflowFactory = new WebApplicationFactory<WorkflowHost.Program>()
                .WithWebHostBuilder(x => x.ConfigureAppConfiguration(cfg =>
                    {
                        cfg.AddJsonFile(configPath);
                        
                    }));
        }

        [Fact]
        public async Task RunTest()
        {
            var content = new StringContent(MrDOrder(), UTF8Encoding.UTF8, "application/json");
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

            var createOrder = await client
                .PostAsync("/MrD", content);
            
            response.EnsureSuccessStatusCode();
            createOrder.EnsureSuccessStatusCode();

            await Task.Delay(50000000);

        }

        string MrDOrder()
        {
            var mrDOrderRequest = new MrDOrderRequest
            {
                Id = Guid.NewGuid().ToString(),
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
