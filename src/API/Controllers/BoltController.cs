using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;
using System.Threading.Tasks;

namespace API.Controllers
{
    public class BoltController : BaseController
    {
        public BoltController(ILogger<BoltController> logger, IMessageSession messageSession) : base(logger, messageSession)
        {
        }

        [HttpPost]
        public async Task<IActionResult> Post()
        {
            return Ok();
        }
    }
}
