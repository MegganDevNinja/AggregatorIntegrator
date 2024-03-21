using System;
using System.Threading.Tasks;
using Common;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Automation
{
	public class ScaleUpOrderProcessor
	{

		private readonly ILogger<ScaleUpOrderProcessor> _logger;
		private readonly IQueueLengthService _queueLengthService;
		private readonly IAutoScaleService _autoScaleService;
		private readonly Settings _settings;
		private readonly AzureCredentials _azureCredentials;

		public ScaleUpOrderProcessor(ILogger<ScaleUpOrderProcessor> logger, IQueueLengthService queueLengthService, IAutoScaleService autoScaleService, IOptions<Settings> configuration, IOptions<AzureCredentials> azCredentials)
		{

			_logger = logger;
			_queueLengthService = queueLengthService;
			_autoScaleService = autoScaleService;
			_settings = configuration.Value;
			_azureCredentials = azCredentials.Value;

		}
		[FunctionName("ScaleUpOrderProcessor")]
		public async Task Run([TimerTrigger("%ScaleUpCronExpression%")] TimerInfo myTimer)
		{
			try
			{
				var queueLength = await _queueLengthService.GetQueueLength(_settings.StorageConnectionString, Constants.Endpoints.OrderProcessor.ToLower());

				var maxQueueLengthProp = await _queueLengthService.GetMaxQueueLengthProperty();
				if ((queueLength >= maxQueueLengthProp) && (await _autoScaleService.CanScaleAppServicePlanUp(_azureCredentials)))
				{
					var autoScaleResult = await _autoScaleService.ScaleUpAppServicePlan(_azureCredentials);
					_logger.LogInformation($"AutoScalling on queue {Constants.Endpoints.OrderProcessor} : IsSuccess: {autoScaleResult.Item1} : Instance Count:{autoScaleResult.Item2}");
				}
			}
			catch (Exception ex)
			{
				_logger.LogError($"AutoScalling Up on queue {Constants.Endpoints.OrderProcessor} : Exception: {ex.Message}, Exception {ex}");
			}
		}
	}
}
