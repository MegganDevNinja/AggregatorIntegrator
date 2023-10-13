using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using API.Models;
using API.Models.Extensions;
using CSharpFunctionalExtensions;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NServiceBus;
using Persistence;

namespace API.Controllers
{
	[Authorize]
    public class KioskController : BaseController
    {
        private readonly Repository _repository;

        public KioskController(ILogger<KioskController> logger, IMessageSession messageSession, Repository repository, TelemetryClient telemetryClient) : 
			base(logger, messageSession, telemetryClient)
        {
            _repository = repository;
        }

        [HttpGet]
		public async Task<IActionResult> Get() => 
			Ok("Boooom");

		[HttpPost]
		public async Task<IActionResult> Post() =>
			Ok();
		
    }

	
}
