using System.Linq;
using System.Threading.Tasks;
using Common;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Utilities;

namespace Automation
{
    public class RefreshLookupData
    {
		private readonly Settings _settings;
		private readonly ILogger<RefreshLookupData> _logger;
		private readonly LookupDataGenerator _lookupDataGenerator;
		private readonly MenuGenerationSettings _menuGenerationSettings;

		public RefreshLookupData(ILogger<RefreshLookupData> logger,
								 LookupDataGenerator lookupDataGenerator, 
								 IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_logger = logger;
			_lookupDataGenerator = lookupDataGenerator;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

        [FunctionName("RefreshLookupData")]
        public async Task Run([TimerTrigger("0 0 2 * * *")]TimerInfo myTimer, ILogger log)
        {
			_logger.LogInformation($"Started {nameof(RefreshLookupData)}");

			await _lookupDataGenerator.RefreshLookupData();

			await _lookupDataGenerator.RefreshItemLookupData(AggregatorIntegrator.Contracts.OrderAggregator.MrD, _menuGenerationSettings.UploadSettings.MenuTypeToStoreMapping.Select(x => x.StoreId).ToArray());

			_logger.LogInformation($"Completed {nameof(RefreshLookupData)}");
		}
    }
}
