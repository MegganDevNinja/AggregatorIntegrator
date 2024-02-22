using System.Linq;
using System.Threading.Tasks;
using API.Controllers;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Persistence;
using Persistence.Entities;

namespace API.OrderRouting
{
	public class OrderProcessSelector
	{
		private readonly OheicsProcess _oheicsOrderProcess;
		private readonly TS2Process _ts2OrderProcess;
		private readonly Repository _repository;
		internal readonly ILogger<OrderProcessSelector> _logger;

		public OrderProcessSelector(OheicsProcess oheicsOrderProcess, TS2Process ts2OrderProcess, Repository repository, ILogger<OrderProcessSelector> logger)
		{
			_oheicsOrderProcess = oheicsOrderProcess;
			_ts2OrderProcess = ts2OrderProcess;
			_repository = repository;
			_logger = logger;
		}

		public async Task<Result<IOrderProcessService>> SelectOrderProcess(AggregatorIntegrator.Contracts.Order order)
		{
			//Just using oheicsstores table for now as we have not added the masterstores entity
			var stores = await _repository.GetStores();
			var store = stores.FirstOrDefault(x => x.PartitionKey == order.StoreId);

			if (store is null)
			{
				_logger.LogError($"Could not find store for store id: {order.StoreId}");
				return Result.Failure<IOrderProcessService>($"Store could not be found for store id {order.StoreId}.");
			}
			
			//Assuming we add a ts2 flag in the masterstores table
			if (store.IsTs2Process)
				return _ts2OrderProcess;
			else
				return _oheicsOrderProcess;
		}
	}
}
