using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using API.Models;
using API.Models.Extensions;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NServiceBus;
using OrderRouting;
using Persistence;
using Utilities;

namespace API.Controllers
{
	//[Authorize]
	public class MrDController : BaseController
	{
		private readonly Repository _repository;
		private readonly MrDMenuGenerator _menuGenerator;
		private readonly OrderProcessOrchestrator _processOrchestrator;
		private readonly Settings _settings;

		public MrDController(ILogger<MrDController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient, MrDMenuGenerator menuGenerator, OrderProcessOrchestrator processOrchestrator, IOptions<Settings> settings) :
			base(logger, messageSession, telemetryClient)
		{
			_repository = repository;
			_menuGenerator = menuGenerator;
			_processOrchestrator = processOrchestrator;
			_settings = settings.Value;
		}

		[HttpPost]
		public Task<IActionResult> Post(MrDOrderRequest request) =>
		Log(request)
			.AsOrder()
					 .Check(async x => await _repository.Add(x))
					 .Tap(async result =>
					 {
						 var sendOptions = new SendOptions();
						 sendOptions.SetHeader("TimeReceived", DateTimeOffset.UtcNow.ToString("o"));
						 Result<bool> isTsStore = false;
						 
						 if (!_settings.TSApiSettings.IgnoreTSFlag)
						 {
							 isTsStore = await _processOrchestrator.SelectOrderProcess(result.StoreId);
						 }
						 await _messageSession.Send(new PlaceOrder()
						 {
							 OrderId = result.Id,
							 StoreId = result.StoreId,
							 Aggregator = OrderAggregator.MrD,
							 NotificationEndpoint = request.NotificationEndpoint,
							 IsTsStore = isTsStore.Value

						 }, sendOptions);
						})
					 .TapError(error => _logger.LogError(error))
			.Finally<Order, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));


		[HttpGet]
		public async Task<IActionResult> GetMenu()
		{
			var menu = await _menuGenerator.GetMrDMenuJson();

			if (menu.IsFailure)
				return BadRequest($"Error generating menu for Mr D: {menu.Error}");

			return Ok(menu.Value);
		}

		[HttpGet("whatsapp/webhook")]
		public IActionResult VerifyWebhook(
			[FromQuery] string hub_mode,
			[FromQuery] string hub_challenge,
			[FromQuery] string hub_verify_token)
			{
				const string VERIFY_TOKEN = "MySecureToken123"; // Must match the one in Meta

				if (hub_mode == "subscribe" && hub_verify_token == VERIFY_TOKEN)
				{
					return Content(hub_challenge); // Meta expects this response for verification
				}

				return Unauthorized();
			}
	}
}
