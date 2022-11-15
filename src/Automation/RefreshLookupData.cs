using System;
using Common;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Automation
{
    public class RefreshLookupData
    {
		private readonly MenuGenerationSettings menuSettings;

		public RefreshLookupData(IOptions<MenuGenerationSettings> menuSettings)
		{
			this.menuSettings = menuSettings.Value;
		}

        [FunctionName("RefreshLookupData")]
        public void Run([TimerTrigger("0 */5 * * * *")]TimerInfo myTimer, ILogger log)
        {
            log.LogInformation($"C# Timer trigger function executed at: {DateTime.Now}");
        }
    }
}
