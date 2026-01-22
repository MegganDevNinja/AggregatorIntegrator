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
using Utilities.MenuGenerators.Kiosk;
using OrderValidationAndRetryService = API.Service.OrderValidationAndRetryService;

namespace API.Controllers
{
	[Authorize]
	public class KioskController : BaseController
	{
		private readonly TransactionServicesKioskMenuGenerator _kioskMenuGenerator;

		public KioskController(ILogger<KioskController> logger, IMessageSession messageSession, TelemetryClient telemetryClient, TransactionServicesKioskMenuGenerator kioskMenuGenerator
			) :
			base(logger, messageSession, telemetryClient)
		{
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
	}

	
}
