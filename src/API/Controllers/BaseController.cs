using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace API.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public abstract class BaseController : ControllerBase
    {
        internal readonly IMessageSession _messageSession;
        internal readonly ILogger<BaseController> _logger;

        public BaseController(ILogger<BaseController> logger, IMessageSession messageSession)
        {
            _messageSession = messageSession;
            _logger = logger;
        }
    }
}
