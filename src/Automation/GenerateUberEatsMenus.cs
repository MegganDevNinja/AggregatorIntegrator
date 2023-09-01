using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Utilities;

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
			try
			{
				await _uberMenuGenerator.CreateUberEatsMenu();
			}
			catch (Exception ex)
			{
				_logger.LogError($"Error occurred in generating menus for UberEats:{ex}");
				return new BadRequestResult();
			}

			_logger.LogInformation("Completed UberEats Menu Generation");

			return new OkResult();
		}
    }
}
