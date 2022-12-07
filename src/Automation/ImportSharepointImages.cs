using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Utilities;
using System;
using Common;
using Microsoft.Extensions.Options;
using AggregatorIntegrator.Contracts;

namespace Automation
{
    public class ImportSharepointImages
    {
		private readonly ILogger<ImportSharepointImages> _logger;
		private readonly SharepointImageUploader _sharepointImageUploader;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly MrDMenuGenerator _mrDMenuGenerator;

		public ImportSharepointImages(ILogger<ImportSharepointImages> logger, SharepointImageUploader sharepointImageUploader, IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_logger = logger;
			_sharepointImageUploader = sharepointImageUploader;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

        [FunctionName("ImportSharepointImages")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
            ILogger log)
        {

				_menuGenerationSettings.MrD.MenuTypeToStoreMapping.ForEach(async x => {
					await _sharepointImageUploader.GetMenuAndImagesAndSave(x.StoreId, OrderAggregator.MrD);
				});

			_logger.LogInformation("Completed ImportSharepointImages");

            return new OkResult();
        }
    }
}
