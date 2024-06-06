using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using API.Models;
using API.Models.Extensions;
using API.Service;
using CSharpFunctionalExtensions;
using Kiosk;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using NServiceBus;
using Persistence;
using UberEats.Order;
using Utilities;
using OrderValidationAndRetryService = API.Service.OrderValidationAndRetryService;

namespace API.Controllers
{
	[Authorize]
	public class KioskController : BaseController
	{
		private readonly Repository _repository;
		private readonly TransactionServicesKioskMenuGenerator _kioskMenuGenerator;
		private readonly OrderValidationAndRetryService _orderValidationAndRetryService;

		public KioskController(ILogger<KioskController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient, TransactionServicesKioskMenuGenerator kioskMenuGenerator, OrderValidationAndRetryService orderValidationAndRetryService
			) :
			base(logger, messageSession, telemetryClient)
		{
			_repository = repository;
			_kioskMenuGenerator = kioskMenuGenerator;
			_orderValidationAndRetryService = orderValidationAndRetryService;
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
				   IsTsStore = true,
				   TableNumber = result?.TableNumber
			   }))
			   .TapError(error => _logger.LogError(error))
			   .Finally<Order, IActionResult>(result => result.IsSuccess ? Ok($"Order {request.OrderId} successfully received") : BadRequest(result.Error));

		[HttpGet("{storeId}/Status/{orderId}")]
		public async Task<IActionResult> Status(string orderId, string storeId)
		{
			var rowKey = KioskSystemUniqueId.KioskUniqueId(orderId, storeId);
			
			var repoOrder = await _repository.Get(rowKey);
			if (repoOrder is null)
				return BadRequest($"Error retrieving order for OrderId: {orderId}.");
			var orderStatus =  await _orderValidationAndRetryService.ValidateOrder(orderId, repoOrder);

			return Ok(orderStatus.Value);

		}

		//[TODO: Stefan] Still needs to be implemented
		[HttpPost("Retry")]
		public async Task<IActionResult> Retry(KioskOrderRequest retryRequest) //=>
		{
			var orderStatus = await _orderValidationAndRetryService.RetryKioskOrder(retryRequest);

			if (orderStatus.IsFailure)
				return BadRequest($"Error generating menu: {orderStatus.Error}");

			return Ok($"Retry Order {retryRequest.OrderId} successfully received");

		}
		//	 Log(request)
		//	   .AsOrder()
		//	   .Check(async x => await _repository.GetOrder(x))
		//	   .Tap(async result => await _orderValidationAndRetryService.ValidateOrder(result))
		//	   .TapError(error => _logger.LogError(error))
		//	   .Finally<Order, IActionResult>(result => result.IsSuccess ? Ok($"Order {request.OrderId} successfully received : {result}") : BadRequest(result.Error));


		//Log(request)
		// .AsOrder()
		// .Check(async x => await _repository.GetOrder(x))
		// .Tap(async result => await _messageSession.Send(new PlaceOrder()
		// {
		//  OrderId = result.Id,
		//  StoreId = result.StoreId,
		//  Reference = request.Reference,
		//  Aggregator = OrderAggregator.Kiosk,
		//  OrderPaymentOption = request.OrderPaymentOption,
		//  IsTsStore = true
		// }))
		// .TapError(error => _logger.LogError(error))
		// .Finally<Order, IActionResult>(result => result.IsSuccess ? Ok($"Order {request.OrderId} successfully received") : BadRequest(result.Error));

	}

	
}
