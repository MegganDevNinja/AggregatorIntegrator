using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using API.Authentication;
using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NServiceBus;
using Persistence;
using UberEats.Contracts.Commands;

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
		public Task<IActionResult> Post(UberEatsOrderRequest request)
		{
			_logger.LogInformation(JsonConvert.SerializeObject(request));

			return request.AsOrder()
				.Check(async x =>await _repository.Add(x))
				.Tap(async result => await _messageSession.Send(new UberEatsStartOrder() { OrderId = result.Id }))
				.OnFailure(error => _logger.LogError(error))
				.Finally<Order, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));
		}
    }
}
