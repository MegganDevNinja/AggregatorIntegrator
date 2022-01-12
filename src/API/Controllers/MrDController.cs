using API.Attributes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiKey]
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

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            return Ok();
        }
    }
}
