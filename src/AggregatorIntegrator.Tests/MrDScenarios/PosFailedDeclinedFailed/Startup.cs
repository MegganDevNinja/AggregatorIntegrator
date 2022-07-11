using System.Collections.Generic;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MrD;
using Persistence;
using PoS;

namespace AggregatorIntegrator.Tests.MrDScenarios.PosFailedDeclinedFailed
{
	public class Startup
	{
		public Startup(IConfiguration configuration)
		{
			Configuration = configuration;
		}

		public IConfiguration Configuration { get; }

		public void ConfigureServices(IServiceCollection services)
		{
			services.AddApplicationInsightsTelemetry(options =>
			{
				options.EnableRequestTrackingTelemetryModule = true;
			});

			var mockRepo = new Mock<Repository>();
			mockRepo.Setup(e => e.Get(It.IsAny<string>())).Returns(Task.FromResult(Order.CreateOrder("a", "d", "1", new List<Order.Item> { new Order.Item("", 1, 1, new List<Order.Item>()) }, OrderStatus.Ingested, OrderAggregator.MrD)));
			mockRepo.Setup(e => e.Update(It.IsAny<Order>())).Returns(Task.CompletedTask);

			var mockOheicsService = new Mock<OHEICSService>();
			mockOheicsService.Setup(e => e.CreateOrder(It.IsAny<Order>())).Returns(Task.FromResult(Result.Failure("Fail for testing")));

			var mockMrDService = new Mock<MrDService>();
			mockMrDService.Setup(e => e.OrderFailed(It.IsAny<string>())).Returns(Task.FromResult(Result.Failure("Fail for testing")));

			services.AddSingleton(mockOheicsService.Object);
			services.AddSingleton(mockMrDService.Object);
			services.AddSingleton(mockRepo.Object);
		}

		public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
		{
		}
	}
}
