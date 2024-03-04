using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Utilities;

namespace Automation
{
    public class GenerateMenus
    {
		private readonly ILogger<GenerateMenus> _logger;
		private readonly MrDMenuGenerator _mrDMenuGenerator;

		public GenerateMenus(ILogger<GenerateMenus> logger,
								 MrDMenuGenerator mrDMenuGenerator)
		{
			_logger = logger;
			_mrDMenuGenerator = mrDMenuGenerator;
		}

        [FunctionName("GenerateMenus")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
            ILogger log)
        {

			var menuGenerateResponse = await _mrDMenuGenerator.UpdateMrDMenus();

			_logger.LogInformation("Completed MrD Menu Generation");

            return new OkObjectResult(menuGenerateResponse);
        }
    }
}
