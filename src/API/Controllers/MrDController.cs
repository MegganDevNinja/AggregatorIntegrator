using AggregatorIntegrator.Contracts;
using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MrD.Contracts.Commands;
using Newtonsoft.Json;
using NServiceBus;
using Persistance;
using System.Threading.Tasks;

namespace API.Controllers
{
    public class MrDController : BaseController
    {
        private readonly Repository _repository;

        public MrDController(ILogger<MrDController> logger, IMessageSession messageSession, Repository repository) : base(logger, messageSession)
        {
            _repository = repository;
        }

        [HttpGet]
        public IActionResult Rihan()
        {
            return new OkResult();
        }

        [HttpPost]
        public Task<IActionResult> Post(MrDOrderRequest request) =>
            request.AsOrder()
                .Tap(async x =>
                {
                    _logger.LogInformation(JsonConvert.SerializeObject(request));
                    await _repository.Add(x);
                })
                .Tap(async result => await _messageSession.Send(new MrDPlaceOrder { OrderId = result.Id }))
                .OnFailure(error => _logger.LogError(error))
                .Finally<Order, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));
    }
}
