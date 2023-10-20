using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MrD;
using NServiceBus;
using Persistence;
using UberEats;

namespace API.Controllers
{
	//[Authorize]
	public class KioskController : BaseController
    {
        private readonly Repository _repository;
		private readonly UberService _uberService;
		private readonly MrDRSSPService _mrDService;

        public KioskController(ILogger<KioskController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient, UberService uberService, MrDRSSPService mrDService) : 
			base(logger, messageSession, telemetryClient)
        {
            _repository = repository;
			_uberService = uberService;
			_mrDService = mrDService;
        }

		[HttpGet]
		public async Task<IActionResult> GetMenu(GetMenuRequest request)
		{
			Result<object> menu; 
			
			switch (request.Aggregator)
			{
				case 0:
					menu = await _uberService.GetMenu(request.UberStoreId);
					break;
				case 1:
					menu = await _mrDService.GetMenu(request.MrDMenuId);
					break;
				default:
					return BadRequest("Unsupported aggregator");
			}

			if (menu.IsFailure)
				return BadRequest($"Error retrieving menu: {menu.Error}");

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
				   Aggregator = OrderAggregator.Kiosk,
				   NotificationEndpoint = request.NotificationEndpoint
			   }))
			   .TapError(error => _logger.LogError(error))
			   .Finally<Order, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));

	}

	
}
