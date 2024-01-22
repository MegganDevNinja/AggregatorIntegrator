using System;
using System.Linq;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Persistence;
using UberEats;
using Utilities;

namespace Automation
{
	public class UberMenuUploadValidation
    {
		private readonly ILogger<UberMenuUploadValidation> _logger;
		private readonly Repository _repository;
		private readonly UberService _uberService;
		public UberMenuUploadValidation(ILogger<UberMenuUploadValidation> logger, Repository repository, UberService uberService)
		{
			_logger = logger;
			_repository = repository;
			_uberService = uberService;
		}

		[FunctionName("UberMenuUploadValidation")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
            ILogger log)
        {

			var stores = await _repository.GetStores();
			var uberStores = await _uberService.GetAllStores();
			var menuUploadedCount = 0;

			foreach (var store in stores.Where(x => x.RowKey.Trim() == nameof(OrderAggregator.UberEats)))
			{
				var uberStore = uberStores.Value.stores.FirstOrDefault(x => x.merchant_store_id == store.PartitionKey);

				if (uberStore is null)
					continue;

				await ValidateMenu(uberStore, store.MenuType, store.PricingGroup);
				menuUploadedCount++;
			}
			Console.WriteLine($"{menuUploadedCount} menus for UberEats has been uploaded successfully");
			return new OkResult();

		}

		private async Task ValidateMenu(UberEats.Order.Store uberStore, string menuType, string pricingGroup)
		{
			var menu = await _uberService.GetMenu(uberStore.store_id);
			var modifierIds = menu.Value.items.SelectMany(x => x.modifier_group_ids.ids);

			if (modifierIds.Any(string.IsNullOrEmpty))
			{
				_logger.LogError($"Menu for store {uberStore.name} has empty modifier group ids");
				Console.WriteLine($"Menu for store {uberStore.name} has empty modifier group ids");
			}
			
			menu.Value.menus[0].title.translations.TryGetValue("en", out var menuTitle);
			
			if (!menuTitle.Contains(DateTime.Now.Date.ToString("M/dd/yyyy")))
			{
				_logger.LogError($"Menu for store {uberStore.name} was not uploaded");
				Console.WriteLine($"Menu for store {uberStore.name} was not uploaded");
			}

			if(!menuTitle.Contains($"{menuType}_{pricingGroup}"))
			{
				Console.WriteLine($"{uberStore.name} pricing group should be {menuType}_{pricingGroup}");
			}
		}
	}
}
