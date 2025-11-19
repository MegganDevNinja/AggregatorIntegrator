using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Utilities.MenuGenerators.UberEats;

namespace Automation
{
	public class TSGenerateUberEatsMenus
    {
		private readonly ILogger<TSGenerateUberEatsMenus> _logger;
		private readonly TransactionServicesMenuGenerator _uberMenuGenerator;

		public TSGenerateUberEatsMenus(ILogger<TSGenerateUberEatsMenus> logger, TransactionServicesMenuGenerator TSUberMenuGenerator)
		{
			_logger = logger;
			_uberMenuGenerator = TSUberMenuGenerator;
		}

		[Function("TSGenerateUberEatsMenus")]
		public async Task Run(
			[HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
			ILogger log)
		{
			try
			{
			  await _uberMenuGenerator.CreateUberEatsMenu();
			}
			catch (Exception ex)
			{
			_logger.LogError($"Error occurred in generating menus for UberEats:{ex}");
				 new BadRequestObjectResult(ex);
			}

			_logger.LogInformation("Completed UberEats Menu Generation");

		}
	}
}
