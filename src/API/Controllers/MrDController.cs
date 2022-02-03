using AggregatorIntegrator.Contracts.Commands;
using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NServiceBus;
using System.Threading.Tasks;

namespace API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class MrDController : ControllerBase
    {
        private readonly IMessageSession _messageSession;
        private readonly ILogger<MrDController> _logger;

        public MrDController(IMessageSession messageSession, ILogger<MrDController> logger)
        {
            _messageSession = messageSession;
            _logger = logger;
        }

        [HttpPost]
        public Task<IActionResult> Post(MrDOrderRequest request) =>
            request.AsOrder()
                .Tap(() => _logger.LogInformation(JsonConvert.SerializeObject(request)))
                .Tap(async result => await _messageSession.Send(result))
                .OnFailure(error => _logger.LogError(error))
                .Finally<MrDPlaceOrder, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));
    }
}
