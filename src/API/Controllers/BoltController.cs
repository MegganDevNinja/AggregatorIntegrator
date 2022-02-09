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

namespace API.Controllers
{
    [Authorize]
    public class BoltController : BaseController
    {
        public BoltController(ILogger<BoltController> logger, IMessageSession messageSession) : base(logger, messageSession)
        {
        }

        [HttpPost("Create")]
        public Task<IActionResult> Post(BoltOrderRequest request) =>
            request.AsOrder()
                .Tap(() => _logger.LogInformation(JsonConvert.SerializeObject(request)))
                .Tap(async result => await _messageSession.Send(result))
                .OnFailure(error => _logger.LogError(error))
                .Finally<BoltPlaceOrder, IActionResult>(result => result.IsSuccess ? Ok() : BadRequest(result.Error));

        [HttpPost("Cancel")]
        public async Task<IActionResult> CancelOrder(BoltCancelOrder request)
        {
            return Ok();
        }

        [HttpPost("Update")]
        public async Task<IActionResult> UpdateOrder(BoltProviderStatusUpdate request)
        {
            return Ok();
        }
    }
}
