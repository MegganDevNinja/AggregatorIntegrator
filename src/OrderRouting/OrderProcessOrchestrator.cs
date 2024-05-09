using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Persistence;

namespace OrderRouting
{
	public class OrderProcessOrchestrator
	{
		private readonly OheicsProcess _oheicsOrderProcess;
		private readonly TS2Process _ts2OrderProcess;
		private readonly Repository _repository;
		internal readonly ILogger<OrderProcessOrchestrator> _logger;

		public OrderProcessOrchestrator(OheicsProcess oheicsOrderProcess, TS2Process ts2OrderProcess, Repository repository, ILogger<OrderProcessOrchestrator> logger)
		{
			_oheicsOrderProcess = oheicsOrderProcess;
			_ts2OrderProcess = ts2OrderProcess;
			_repository = repository;
			_logger = logger;
		}

		public async Task<Result<IOrderProcessService>> SelectOrderProcess(string storeId)
		{
			//Just using oheicsstores table for now as we have not added the masterstores entity
			var stores = await _repository.GetStores();
			var store = stores.FirstOrDefault(x => x.PartitionKey == storeId);

			if (store is null)
			{
				_logger.LogError($"Could not find store for store id: {storeId}");
				return Result.Failure<IOrderProcessService>($"Store could not be found for store id {storeId}.");
			}
			
			//Assuming we add a ts2 flag in the masterstores table
			if (store.IsTs2Process)
				return _ts2OrderProcess;
			else
				return _oheicsOrderProcess;
		}
	}
}
