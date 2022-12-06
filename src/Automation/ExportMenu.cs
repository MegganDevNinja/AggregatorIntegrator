using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Utilities;
using AggregatorIntegrator.Contracts;

namespace Automation
{
    public class ExportMenu
    {
		private readonly ILogger<ExportMenu> _logger;
		private readonly MenuExporter _menuExporter;

		public ExportMenu(ILogger<ExportMenu> logger, MenuExporter menuExporter)
		{
			_logger = logger;
			_menuExporter = menuExporter;
		}

        [FunctionName("ExportMenu")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)] HttpRequest req,
            ILogger log)
        {
			_logger.LogInformation("Export menu started");

            string storeId = req.Query["StoreId"];
			string aggregator = req.Query["AggregatorId"];

			await _menuExporter.ExportMenuToStorage(storeId, (OrderAggregator)Enum.Parse(typeof(OrderAggregator),aggregator));

			_logger.LogInformation("Export menu completed");

			return new OkResult();
		}
    }
}
