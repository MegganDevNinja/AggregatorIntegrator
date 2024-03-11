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

		public ScaleUpOrderProcessor(ILogger<ScaleUpOrderProcessor> logger, IQueueLengthService queueLengthService, IOptions<Settings> configuration,IOptions<AzureCredentials> azCredentials)
		{

			_logger = logger;
			_queueLengthService = queueLengthService;
			_settings = configuration.Value;
			_azureCredentials = azCredentials.Value;

		}
		[FunctionName("ScaleUpOrderProcessor")]
        public async Task Run([TimerTrigger("0 */5 * * * *")]TimerInfo myTimer)
        {
			//_settings.QueueConnectionString = "DefaultEndpointsProtocol=https;AccountName=staggintprod;AccountKey=QcNG1gcvRgrfS7eW1MLP0RoAYyxJ90CO5RnsIAy9Ot3kHYD3q0ZXw5AHued0ERTRBDiH1CqPNL/liup4JIXBHw==;EndpointSuffix=core.windows.net";
			var queueLength = await _queueLengthService.GetQueueLength(_settings.QueueConnectionString, Constants.Endpoints.OrderProcessor);

			//Retrieve queue length scaling property from table storage
			var maxQueueLengthProp = await _queueLengthService.GetMaxQueueLengthProperty();
			if(queueLength > maxQueueLengthProp)
			{
				var autoScaleResult = await _autoScaleService.ScaleUpAppServicePlan(_azureCredentials);
				_logger.LogInformation($"AutoScalling on queue {Constants.Endpoints.OrderProcessor} : IsSuccess: {autoScaleResult.Item1} : Instance Count:{autoScaleResult.Item2}");
			}

            _logger.LogInformation($"C# Timer trigger function executed at: {DateTime.Now}");
        }
    }
}
