using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    public class RihanController : ControllerBase
    {
        [HttpGet("/Asb")]
        public IActionResult Index()
        {
            return new OkResult();
        }
    }
}
