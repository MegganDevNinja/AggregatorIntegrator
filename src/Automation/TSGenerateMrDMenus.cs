using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Utilities;
using Utilities.Interfaces;

namespace Automation
{
    public class TSGenerateMrDMenus
    {
        private readonly ILogger<TSGenerateMrDMenus> _logger;
		private readonly TransactionServicesMrDMenuGenerator _mrDMenuGenerator;

		public TSGenerateMrDMenus(ILogger<TSGenerateMrDMenus> logger, TransactionServicesMrDMenuGenerator mrDMenuGenerator, IVariantStrategyFactory variantStrategyFactory)
        {
            _logger = logger;
			_mrDMenuGenerator = mrDMenuGenerator;
        }

        [Function("TSGenerateMrDMenus")]
		public async Task Run(
			[HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
			ILogger log)
		{
			try
			{
				await _mrDMenuGenerator.MenuGenerator();
			}
			catch (Exception ex)
			{
				_logger.LogError($"Error occurred in generating menus for MrD:{ex}");
				new BadRequestObjectResult(ex);
			}
			_logger.LogInformation("Completed MrD Menu Generation");
		}
	}
}
