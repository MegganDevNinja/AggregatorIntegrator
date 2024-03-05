using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using API.Attributes;
using API.Models;
using API.Models.Extensions;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using NServiceBus;
using Persistence;
using UberEats;
using Utilities;

namespace API.Controllers
{
	public class UberEatsController : BaseController
	{
		private readonly Repository _repository;
		private readonly UberMenuGenerator _menuGenerator;

		public UberEatsController(ILogger<UberEatsController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient, UberMenuGenerator menuGenerator) : 
			base(logger, messageSession, telemetryClient)
		{
			_repository = repository;
			_menuGenerator = menuGenerator;
		}

		[HttpPost]
		[UberAuthentication]
		public Task<IActionResult> Post(UberEatsOrderRequest request) =>
			Log(request)
				.AsOrder()
				.Check(async x =>await _repository.Add(x))
				.Tap(async result => await _messageSession.Send(new PlaceOrder() { OrderId = result.Id,Aggregator = OrderAggregator.UberEats }))
				.TapError(error => _logger.LogError(error))
				.Finally<Order, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));

		[HttpGet]
		[UberAuthentication]
		public async Task<IActionResult> GetMenu()
		{
			var menu = await _menuGenerator.GetUberMenuJson();

			if (menu.IsFailure)
				return BadRequest($"Error generating menu for UberEats: {menu.Error}");

			return Ok(menu.Value);
		}
	}
}
