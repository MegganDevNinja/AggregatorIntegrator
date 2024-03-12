using Microsoft.ApplicationInsights;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;
using PoS;

namespace API.Controllers
{
	
	[ApiController]
	public class TSController : BaseController
	{
		private readonly TransactionService _service;
		public TSController(ILogger<TSController> logger, IMessageSession messageSession, TelemetryClient telemetryClient, TransactionService service) : base(logger, messageSession, telemetryClient)
		{
			_service = service;
		}

		[HttpGet]
		public async Task<IActionResult> GetToken()
		{
			var token = await _service.GetAccessToken();

			return Ok(token.Value);
		}
	}
}
