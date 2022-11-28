using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Common;
using Microsoft.Extensions.Options;
using Utilities;

namespace Automation
{
    public class GenerateMenus
    {
		private readonly ILogger<GenerateMenus> _logger;
		private readonly MrDMenuGenerator _mrDMenuGenerator;
		private readonly IOptions<MenuGenerationSettings> _menuGenerationSettings;

		public GenerateMenus(ILogger<GenerateMenus> logger,
								 MrDMenuGenerator mrDMenuGenerator,
								 IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_logger = logger;
			_mrDMenuGenerator = mrDMenuGenerator;
			_menuGenerationSettings = menuGenerationSettings;
		}

        [FunctionName("GenerateMenus")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)] HttpRequest req,
            ILogger log)
        {

			await _mrDMenuGenerator.UpdateMrDMenus();

			_logger.LogInformation("Completed MrD Menu Generation");

            return new OkResult();
        }
    }
}
