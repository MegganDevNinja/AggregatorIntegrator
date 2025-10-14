using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using API.Attributes;
using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;
using Persistence;
using Utilities;

namespace API.Controllers
{
	public class UberEatsController : BaseController
	{
		private readonly Repository _repository;

		public UberEatsController(ILogger<UberEatsController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient) : 
			base(logger, messageSession, telemetryClient)
		{
			_repository = repository;
		}

		[HttpPost]
		[UberAuthentication]
		public Task<IActionResult> Post(UberEatsOrderRequest request) =>
			Log(request)
				.AsOrder()
				.Check(async x => await _repository.Add(x))
				.Tap(async result => 
				{
					var sendOptions = new SendOptions();
					sendOptions.SetHeader("TimeReceived", DateTimeOffset.UtcNow.ToString("o"));
					
					await _messageSession.Send(new PlaceOrder()
					{
						OrderId = result.Id,
						Aggregator = OrderAggregator.UberEats
					}, sendOptions);
				})
				.TapError(error => _logger.LogError(error))
				.Finally<Order, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));
	}
}
