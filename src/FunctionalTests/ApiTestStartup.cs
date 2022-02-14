using API;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FunctionalTests
{
    public class ApiTestStartup : Startup
    {
        public ApiTestStartup(IConfiguration configuration) : base(configuration)
        {
        }

        public override void ConfigureServices(IServiceCollection services)
        {
            services.Configure<RouteOptions>(Configuration);
            base.ConfigureServices(services);
        }
    }
}
