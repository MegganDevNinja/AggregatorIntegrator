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
		private readonly Settings _settings;

		public ScaleUpOrderProcessor(ILogger<ScaleUpOrderProcessor> logger, IQueueLengthService queueLengthService, IOptions<Settings> configuration)
		{

			_logger = logger;
			_queueLengthService = queueLengthService;
			_settings = configuration.Value;

		}
		[FunctionName("ScaleUpOrderProcessor")]
        public async Task Run([TimerTrigger("0 */2 * * * *")]TimerInfo myTimer)
        {
			//_settings.QueueConnectionString = "DefaultEndpointsProtocol=https;AccountName=staggintprod;AccountKey=QcNG1gcvRgrfS7eW1MLP0RoAYyxJ90CO5RnsIAy9Ot3kHYD3q0ZXw5AHued0ERTRBDiH1CqPNL/liup4JIXBHw==;EndpointSuffix=core.windows.net";
			var queueLength = await _queueLengthService.GetQueueLength(_settings.QueueConnectionString, "orderprocessor");


			if(queueLength > 100)
			{
				//Scale
			}

            _logger.LogInformation($"C# Timer trigger function executed at: {DateTime.Now}");
        }
    }
}
