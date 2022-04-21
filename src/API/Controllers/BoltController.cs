using API.Models;
using API.Models.Extensions;
using Bolt.Contracts.Commands;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NServiceBus;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using Persistence;

namespace API.Controllers
{
    [Authorize]
    public class BoltController : BaseController
    {
	    private readonly Repository _repository;

	    public BoltController(ILogger<BoltController> logger, IMessageSession messageSession, Repository repository) : base(logger, messageSession)
	    {
		    _repository = repository;
	    }

        [HttpPost("Create")]
        public Task<IActionResult> Post(BoltOrderRequest request) =>
            request.AsOrder()
                .Tap(async x =>
                {
					_logger.LogInformation(JsonConvert.SerializeObject(request));
					await _repository.Add(x);
                })
				.Tap(async result => await _messageSession.Send(new PlaceOrder() 
																		{ 
																			OrderId = result.Id,
																			StoreId = result.StoreId,
																			Aggregator = OrderAggregator.Bolt 
																		}))
                .OnFailure(error => _logger.LogError(error))
                .Finally<Order, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));
		
		[HttpPost("Cancel")]
        public IActionResult CancelOrder(BoltCancelOrder request)
        {
            return Ok();
        }

        [HttpPost("Update")]
        public IActionResult UpdateOrder(BoltProviderStatusUpdate request)
        {
            return Ok();
        }
    }
}
