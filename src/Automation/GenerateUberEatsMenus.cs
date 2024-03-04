using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Utilities;
using Utilities.Models;

namespace Automation
{
	public class GenerateUberEatsMenus
    {
		private readonly ILogger<GenerateUberEatsMenus> _logger;
		private readonly UberMenuGenerator _uberMenuGenerator;

		public GenerateUberEatsMenus(ILogger<GenerateUberEatsMenus> logger, UberMenuGenerator uberMenuGenerator)
		{
			_logger = logger;
			_uberMenuGenerator = uberMenuGenerator;
		}

		[FunctionName("GenerateUberEatsMenus")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
            ILogger log)
        {
			var menuGenerateResponse = new List<MenuResponseModel>();
			try
			{
				menuGenerateResponse = await _uberMenuGenerator.CreateUberEatsMenu();
			}
			catch (Exception ex)
			{
				_logger.LogError($"Error occurred in generating menus for UberEats:{ex}");
				return new BadRequestObjectResult(menuGenerateResponse);
			}

			_logger.LogInformation("Completed UberEats Menu Generation");

			return new OkObjectResult(menuGenerateResponse);
		}
    }
}
