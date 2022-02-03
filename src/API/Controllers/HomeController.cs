using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts.Commands;

namespace API.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class HomeController : ControllerBase
    {
        private readonly IMessageSession _messageSession;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger, IMessageSession messageSession)
        {
            _logger = logger;
            _messageSession = messageSession;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            await _messageSession.Send(new MrDPlaceOrder());

            return Ok();
        }
    }
}
