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
    public class MrDController : BaseController
    {
        private readonly Repository _repository;
		private readonly MrDMenuGenerator _menuGenerator;


        public MrDController(ILogger<MrDController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient, MrDMenuGenerator menuGenerator) : 
			base(logger, messageSession, telemetryClient)
        {
            _repository = repository;
			_menuGenerator = menuGenerator;
        }

        [HttpPost]
        public Task<IActionResult> Post(MrDOrderRequest request) =>            
			Log(request)
				.AsOrder()
                .Check(async x => await _repository.Add(x))
                .Tap(async result => await _messageSession.Send(new PlaceOrder()
				{
					OrderId = result.Id, 
					StoreId = result.StoreId,	
					Aggregator = OrderAggregator.MrD,
					NotificationEndpoint = request.NotificationEndpoint
				}))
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
	}
}
