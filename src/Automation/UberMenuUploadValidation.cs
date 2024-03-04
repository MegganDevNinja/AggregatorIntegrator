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
			var uberEatsStores = stores.Where(x => x.RowKey.Trim() == nameof(OrderAggregator.UberEats));
			var menuUploadedCount = 0; 

			var validationTasks = uberEatsStores.Select(async store =>
			{
				var uberStore = uberStores.Value.stores.FirstOrDefault(x => x.merchant_store_id == store.PartitionKey);
				if (uberStore is not null)
				{
					await ValidateMenu(uberStore, store.MenuType, store.PricingGroup);
					menuUploadedCount++;

				}
			});

			await Task.WhenAll(validationTasks);

			Console.WriteLine($"{menuUploadedCount} menus for UberEats have been uploaded successfully");
			return new OkResult();

		}

		private async Task ValidateMenu(UberEats.Order.Store uberStore, string menuType, string pricingGroup)
		{
			try
			{
				var menu = await _uberService.GetMenu(uberStore.store_id);

				if (!menu.IsSuccess)
					Console.WriteLine($"{uberStore.name}: {menu.Error}");

				var modifierIds = menu.Value.items.SelectMany(x => x.modifier_group_ids.ids);

				Validations(uberStore, menuType, pricingGroup, menu, modifierIds);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"{uberStore.name}: {ex.Message}");
			}
		}

		private void Validations(UberEats.Order.Store uberStore, string menuType, string pricingGroup, CSharpFunctionalExtensions.Result<UberEats.Menu.UberEatsMenu> menu, System.Collections.Generic.IEnumerable<string> modifierIds)
		{
			if (modifierIds.Any(string.IsNullOrEmpty))
			{
				_logger.LogError($"Menu for store {uberStore.name} has empty modifier group ids");
				Console.WriteLine($"Menu for store {uberStore.name} has empty modifier group ids");
			}

			menu.Value.menus[0].title.translations.TryGetValue("en", out var menuTitle);

			if (!menuTitle.Contains(DateTime.Now.Date.ToString("yyyy/MM/dd")))
			{
				_logger.LogError($"Menu for store {uberStore.name} was not uploaded");
				Console.WriteLine($"Menu for store {uberStore.name} was not uploaded");
			}

			if (!menuTitle.Contains($"{menuType}_{pricingGroup}"))
			{
				Console.WriteLine($"{uberStore.name} pricing group should be {menuType}_{pricingGroup}");
			}
		}
	}
}
