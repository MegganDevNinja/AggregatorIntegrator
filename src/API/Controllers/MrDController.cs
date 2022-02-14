using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MrD.Contracts.Commands;
using Newtonsoft.Json;
using NServiceBus;
using System.Threading.Tasks;

namespace API.Controllers
{
    public class MrDController : BaseController
    {
        public MrDController(ILogger<MrDController> logger, IMessageSession messageSession) : base(logger, messageSession)
        {
        }

        [HttpGet]
        public IActionResult Rihan()
        {
            return new OkResult();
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
