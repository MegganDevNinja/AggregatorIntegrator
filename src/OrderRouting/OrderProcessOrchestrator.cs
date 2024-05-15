using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Persistence;

namespace OrderRouting
{
	public class OrderProcessOrchestrator
	{
		private readonly Repository _repository;
		internal readonly ILogger<OrderProcessOrchestrator> _logger;

		public OrderProcessOrchestrator(Repository repository, ILogger<OrderProcessOrchestrator> logger)
		{
			_repository = repository;
			_logger = logger;
		}

		public async Task<Result<bool>> SelectOrderProcess(string storeId)
		{
			//Just using oheicsstores table for now as we have not added the masterstores entity
			var stores = await _repository.GetStores();
			var store = stores.FirstOrDefault(x => x.BKId == storeId);

			if (store is null)
			{
				store = stores.FirstOrDefault(x => x.PartitionKey == storeId);
				if (store is null)
				{
					_logger.LogError($"Could not find store for store id: {storeId}");
					return Result.Failure<bool>($"Store could not be found for store id {storeId}.");
				}

				return false;
			}

			//Assuming we add a ts2 flag in the masterstores table
			return store.IsTs2Process;
		}
	}
}
