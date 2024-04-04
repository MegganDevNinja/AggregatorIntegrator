using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;
using Persistence;
using PoS;

namespace API.Controllers
{

	[ApiController]
	public class TSController : BaseController
	{
		private readonly TransactionService _service;
		private readonly Repository _repository;
		public TSController(ILogger<TSController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient, TransactionService service) : base(logger, messageSession, telemetryClient)
		{
			_service = service;
			_repository = repository;
		}

		[HttpGet]
		public async Task<IActionResult> GetToken()
		{
			var token = await _service.GetAccessToken();

			return Ok(token.Value);
		}

		[HttpPost]
		public Task<IActionResult> Post(UberEatsOrderRequest request) =>
			Log(request)
				.AsOrder()
				.Check(async x => await _repository.Add(x))
				.Tap(async result => await _messageSession.Send(new PlaceOrder() { OrderId = result.Id, Aggregator = OrderAggregator.UberEats }))
				.TapError(error => _logger.LogError(error))
				.Finally<Order, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));
	}
}
