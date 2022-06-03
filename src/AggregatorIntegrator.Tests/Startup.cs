using Bolt;
using Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Persistence;
using PoS;
using System;
using MrD;
using UberEats;
using Moq;
using System.Threading.Tasks;
using System.Collections.Generic;
using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;

namespace AggregatorIntegrator.Tests
{
	public class Startup
	{
		public Startup(IConfiguration configuration)
		{
			Configuration = configuration;
		}

		public IConfiguration Configuration { get; }

		// This method gets called by the runtime. Use this method to add services to the container.
		public void ConfigureServices(IServiceCollection services)
		{
			services.AddApplicationInsightsTelemetry(options =>
			{
				options.EnableRequestTrackingTelemetryModule = true;
			});

			var mockRepo = new Mock<Repository>();
			mockRepo.Setup(e => e.Get(It.IsAny<string>())).Returns(Task.FromResult(Order.CreateOrder("a","d","1",new List<Order.Item> { new Contracts.Order.Item("",1,1,null) },Contracts.OrderStatus.Ingested,Contracts.OrderAggregator.MrD)));
			mockRepo.Setup(e => e.Update(It.IsAny<Order>())).Returns(Task.CompletedTask);

			var mockOheicsService = new Mock<OHEICSService>();
			mockOheicsService.Setup(e => e.CreateOrder(It.IsAny<Order>())).Returns(Task.FromResult(Result.Success()));

			var mockMrDService = new Mock<MrDService>();
			mockMrDService.Setup(e => e.OrderPlaced(It.IsAny<string>())).Returns(Task.FromResult(Result.Success()));

			services.AddSingleton<OHEICSService>(mockOheicsService.Object);
			services.AddSingleton<MrDService>(mockMrDService.Object);
			services.AddSingleton<Repository>(mockRepo.Object);
		}

		// This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
		public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
		{
		}
	}
}
