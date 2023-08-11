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

namespace API.Controllers
{
	[Authorize]
    public class MrDController : BaseController
    {
        private readonly Repository _repository;

        public MrDController(ILogger<MrDController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient) : 
			base(logger, messageSession, telemetryClient)
        {
            _repository = repository;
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
    }
}
