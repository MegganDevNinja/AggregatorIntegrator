using AggregatorIntegrator.Contracts.Commands;
using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;
using System.Threading.Tasks;

namespace API.Controllers
{
    //[HMACAuth]
    [ApiController]
    [Route("api/[controller]")]
    public class UberEatsController : ControllerBase
    {
        private readonly IMessageSession _messageSession;
        private readonly ILogger<UberEatsController> _logger;

        public UberEatsController(IMessageSession messageSession, ILogger<UberEatsController> logger)
        {
            _messageSession = messageSession;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Post(UberEatsOrderRequest request)
        {
            await _messageSession.Send(new UberEatsPlaceOrder());
            return Ok();
        }
    }
}
