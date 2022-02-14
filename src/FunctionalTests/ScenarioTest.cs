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
using Xunit;

namespace FunctionalTests
{
    public class ScenarioTest : IClassFixture<WebApplicationFactory<Program>>
    {
        private WebApplicationFactory<Program> _apiFactory;
        private WebApplicationFactory<WorkflowHost.Program> _workflowFactory;

        public ScenarioTest(WebApplicationFactory<Program> apiFactory)
        {
            _apiFactory = apiFactory;
            _workflowFactory = new WebApplicationFactory<WorkflowHost.Program>();
        }

        [Fact]
        public async Task RunTest()
        {
            var content = new StringContent(MrDOrder(), UTF8Encoding.UTF8, "application/json");
            var client = _apiFactory.CreateClient();
            var workflowHostClient = _workflowFactory.CreateClient();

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
