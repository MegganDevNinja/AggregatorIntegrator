using System;
using System.Linq;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Persistence;
using Persistence.Entities;
using PoS;
using static Utilities.Enums;
using Microsoft.Azure.Functions.Worker;

namespace Automation
{
	public class AddNewStore
	{
		private readonly OHEICSService _oheicsService;
		private readonly ILogger<AddNewStore> _logger;
		private readonly Repository _repository;
		public AddNewStore(OHEICSService oheicsService, Repository repository, ILogger<AddNewStore> logger)
		{
			_oheicsService = oheicsService;
			_repository = repository;
			_logger = logger;
		}

		[Function("AddNewStore")]
		public async Task<IActionResult> Run(
			[HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
			ILogger log)
		{
			//TODO: Rename function app to Populate
			var oheicsStores = await _repository.GetStores();
			var result = await _repository.Get<MasterStores>();
			var masterStores = result.Value;

			foreach (var oheicsStore in oheicsStores)
			{
				var matchingMasterStore = masterStores.FirstOrDefault(masterStore =>
					oheicsStore.PartitionKey == masterStore.UberId ||
					oheicsStore.PartitionKey == masterStore.MrDId);
				if (oheicsStore.IsTs2Process)
				{

					if (matchingMasterStore != null && string.IsNullOrEmpty(oheicsStore.BKId))
					{
						oheicsStore.BKId = matchingMasterStore.RBINumber.ToString();
						await _repository.UpsertStore(oheicsStore);
						_logger.LogInformation($"{oheicsStore.StoreName} has been populated with BKId:{matchingMasterStore.RBINumber.ToString()}");
					}
				}
				else
				{
					_logger.LogError($"{ oheicsStore.StoreName} has not been populated with a BKId as its not flagged for the Ts2Process"); 
				}
			}

			//var storeId = req.Query["storeId"];

			//var aggregator = int.Parse(req.Query["aggregatorId"]) switch
			//{
			//	0 => OrderAggregator.UberEats,
			//	1 => OrderAggregator.MrD,
			//	2 => OrderAggregator.Bolt,
			//	3 => OrderAggregator.Kiosk,
			//	_ => throw new NotImplementedException("Unsupported aggregatorId")
			//};

			//var stores = await _oheicsService.GetStores(aggregator);
			//var menuId = await _oheicsService.GetMenuId(storeId, aggregator);

			//var newStore = stores.Value.FirstOrDefault(store => store.StoreId == int.Parse(storeId));
			//if (newStore == null)
			//	return new BadRequestObjectResult($"{nameof(newStore)} returned null");

			//try
			//{
			//	var storeToAdd = new OheicsStore
			//	{
			//		PartitionKey = newStore.StoreId.ToString(),
			//		RowKey = aggregator.ToString(),
			//		MenuType = int.Parse(menuId.Value) == (int)MenuTypeId.Classic ? MenuType.Classic.ToString() : MenuType.Halaal.ToString(),
			//		StoreName = newStore.StoreName.Split(":")[0].Trim(),
			//		PricingGroup = req.Query["pricingTier"]
			//		//CoffeeType = req.Query["coffeeType"]
			//	};

			//	var response = await _repository.AddStore(storeToAdd);

			//	_logger.LogInformation(response.IsSuccess
			//		? $"Store has been successfully added for {newStore.StoreId}"
			//		: $"Unable to add store for store id: {newStore.StoreId}");
			//}
			//catch(Exception ex)
			//{
			//	_logger.LogError(ex, "An error occurred while trying to add new store");
			//	return new BadRequestResult();
			//}

			return new OkResult();
		}
	}
}
