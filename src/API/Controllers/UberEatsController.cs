using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using API.Authentication;
using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NServiceBus;
using Persistence;

namespace API.Controllers
{
	public class UberEatsController : BaseController
	{
		private readonly Repository _repository;

		public UberEatsController(ILogger<UberEatsController> logger, IMessageSession messageSession, Repository repository) : base(logger, messageSession)
		{
			_repository = repository;
		}

		[HttpPost]
		[UberAuthentication]
		public Task<IActionResult> Post(UberEatsOrderRequest request)
		{
			_logger.LogInformation(JsonConvert.SerializeObject(request));

			return request.AsOrder()
				.Tap(async x =>await _repository.Add(x))
				.Tap(async result => await _messageSession.Send(new PlaceOrder() { OrderId = result.Id, Aggregator = OrderAggregator.UberEats }))
				.OnFailure(error => _logger.LogError(error))
				.Finally<Order, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));
		}
    }
}
