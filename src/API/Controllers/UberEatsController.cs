using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;
using System.Threading.Tasks;
using UberEats.Contracts.Commands;

namespace API.Controllers
{
    //[HMACAuth]
    public class UberEatsController : BaseController
    {
        public UberEatsController(ILogger<UberEatsController> logger, IMessageSession messageSession) : base(logger, messageSession)
        {
        }

        [HttpPost]
        public async Task<IActionResult> Post(UberEatsOrderRequest request)
        {
            await _messageSession.Send(new UberEatsPlaceOrder
            {
                Id = request.Metadata.ResourceId
            });

            return Ok();
        }
    }
}
