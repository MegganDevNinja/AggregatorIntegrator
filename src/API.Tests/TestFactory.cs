using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Bolt.Contracts.Events;
using Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Azure.Cosmos.Table;
using Microsoft.Extensions.Hosting;
using MrD.Contracts.Events;
using NServiceBus;
using NServiceBus.Extensions.IntegrationTesting;
using NServiceBus.Features;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UberEats.Contracts.Events;

namespace API.Tests
{
    public class TestFactory : WebApplicationFactory<Startup>
    {
        protected override IHostBuilder CreateHostBuilder() =>
             Host.CreateDefaultBuilder()
                 .UseNServiceBus(ctxt =>
                 {
                     var endpointConfiguration = new EndpointConfiguration(Constants.SenderEndpointName);

                     endpointConfiguration.UseSerialization<NewtonsoftSerializer>();
                     endpointConfiguration.SetDiagnosticsPath("/custom");
                     endpointConfiguration.SendOnly();

                     // Set up NServiceBus with testing-friendly defaults
                     endpointConfiguration.ConfigureTestEndpoint();

                     // Set up any of your other configuration here
                     var transport = endpointConfiguration.UseTransport<LearningTransport>();
                     var persistence = endpointConfiguration.UsePersistence<LearningPersistence>();

                     endpointConfiguration.UseSerialization<NewtonsoftSerializer>();
                     endpointConfiguration.DisableFeature<TimeoutManager>();
                     endpointConfiguration.SendOnly();

                     transport.Routing().RouteToEndpoint(typeof(MrDOrderReceived).Assembly, Constants.EndpointName);
                     transport.Routing().RouteToEndpoint(typeof(UberEatsOrderReceived).Assembly, Constants.EndpointName);
                     transport.Routing().RouteToEndpoint(typeof(BoltOrderReceived).Assembly, Constants.EndpointName);

                     return endpointConfiguration;
                 })
                 .ConfigureWebHostDefaults(b => b.UseStartup<Startup>());
    }
}
