using System;
using System.Threading.Tasks;
using Common;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Azure.Functions.Worker;

namespace Automation
{
    public class ScaleDownOrderProcessor
    {

		private readonly ILogger<ScaleDownOrderProcessor> _logger;
		private readonly IAutoScaleService _autoScaleService;
		private readonly Settings _settings;
		private readonly AzureCredentials _azureCredentials;

		public ScaleDownOrderProcessor(ILogger<ScaleDownOrderProcessor> logger,IAutoScaleService autoScaleService, IOptions<Settings> configuration,IOptions<AzureCredentials> azCredentials)
		{

			_logger = logger;
			_autoScaleService = autoScaleService;
			_settings = configuration.Value;
			_azureCredentials = azCredentials.Value;

		}
		[Function("ScaleDownOrderProcessor")]
		public async Task Run([TimerTrigger("%ScaleDownCronExpression%")]TimerInfo myTimer)
        {
			try
			{
				if (await _autoScaleService.CanScaleAppServicePlanDown(_azureCredentials))
				{
					var autoScaleResult = await _autoScaleService.ScaleDownAppServicePlan(_azureCredentials);
					_logger.LogInformation($"AutoScalling Down on queue {Constants.Endpoints.OrderProcessor} : IsSuccess: {autoScaleResult.Item1} : Instance Count:{autoScaleResult.Item2}");
				}
			}
			catch (Exception ex)
			{
				_logger.LogError($"AutoScalling Down on queue {Constants.Endpoints.OrderProcessor} : Exception: {ex.Message}, Exception {ex}");
			}
}
    }
}
