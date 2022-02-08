using API.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace API.Tests
{
    public class MrDTests
        : IClassFixture<WebApplicationFactory<Startup>>
    {
        private readonly WebApplicationFactory<Startup> _factory;

        public MrDTests(WebApplicationFactory<Startup> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Post_EndpointReturnsSuccess()
        {
            // Arrange
            var client = _factory.CreateClient();

            var mrDOrderRequest = new MrDOrderRequest
            {
                Id = "",
                Items = new List<MrDItem> { },
                Notes = "",
                NotificationEndpoint = new Uri("http://test"),
                StoreId = "",
                Total = 0,
                Type = ""
            };
            var json = JsonConvert.SerializeObject(mrDOrderRequest);
            var request = new HttpRequestMessage(HttpMethod.Post, "/MrD");
            request.Content = new StringContent(json, Encoding.UTF8);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            request.Headers.Add("Authorization", "Basic Og==");

            // Act
            var response = await client.SendAsync(request);

            // Assert
            response.EnsureSuccessStatusCode();
        }
    }
}
