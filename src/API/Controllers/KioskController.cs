using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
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
	[Authorize]
	public class KioskController : BaseController
	{
		private readonly Repository _repository;
		private readonly TransactionServicesKioskMenuGenerator _kioskMenuGenerator;

		public KioskController(ILogger<KioskController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient, TransactionServicesKioskMenuGenerator kioskMenuGenerator) :
			base(logger, messageSession, telemetryClient)
		{
			_repository = repository;
			_kioskMenuGenerator = kioskMenuGenerator;
		}

		[HttpGet("{storeId}")]
		public async Task<IActionResult> GetMenu(string storeId)
		{
			var menu = await _kioskMenuGenerator.MenuGenerator(storeId);

			if (menu.IsFailure)
				return BadRequest($"Error generating menu: {menu.Error}");

			return Ok(menu.Value);
		}

		[HttpPost]
		public Task<IActionResult> Post(KioskOrderRequest request) =>
		   Log(request)
			   .AsOrder()
			   .Check(async x => await _repository.Add(x))
			   .Tap(async result => await _messageSession.Send(new PlaceOrder()
			   {
				   OrderId = result.Id,
				   StoreId = result.StoreId,
				   Reference = request.Reference,
				   Aggregator = OrderAggregator.Kiosk,
				   OrderPaymentOption = request.OrderPaymentOption,
				   IsTsStore = true
			   }))
			   .TapError(error => _logger.LogError(error))
			   .Finally<Order, IActionResult>(result => result.IsSuccess ? Ok($"Order {request.OrderId} successfully received") : BadRequest(result.Error));

		[HttpPost("Retry")]
		public Task<IActionResult> Retry(KioskOrderRequest request) =>
		   Log(request)
			   .AsOrder()
			   .Check(async x => await _repository.Add(x))
			   .Tap(async result => await _messageSession.Send(new PlaceOrder()
			   {
				   OrderId = result.Id,
				   StoreId = result.StoreId,
				   Reference = request.Reference,
				   Aggregator = OrderAggregator.Kiosk,
				   OrderPaymentOption = request.OrderPaymentOption,
				   IsTsStore = true
			   }))
			   .TapError(error => _logger.LogError(error))
			   .Finally<Order, IActionResult>(result => result.IsSuccess ? Ok($"Order {request.OrderId} successfully received") : BadRequest(result.Error));

	}

	
}
