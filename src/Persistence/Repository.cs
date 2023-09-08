using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Azure;
using Azure.Data.Tables;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace Persistence
{
	public class Repository
    {
        private readonly TableClient _tableClient;
		private readonly TableClient _storesTableClient;
        private const string SerializedDataColumnName = "data";

		protected Repository() { }

        public Repository(IOptions<Settings> options)
        {
            _tableClient = new TableClient(options.Value.StorageConnectionString, Constants.OrdersTableName);
			_storesTableClient = new TableClient(options.Value.StorageConnectionString, Constants.StoresTableName);
        }

        public async Task<Result<Order>> Add(Order order)
        {
			try
			{
				await _tableClient.AddEntityAsync(new TableEntity(nameof(Order), order.Id)
				{
					{ SerializedDataColumnName, JsonConvert.SerializeObject(order)}
				});
			}
			catch (RequestFailedException ex)
			{
				return Result.Failure<Order>(ex.ErrorCode);
			}
			return Result.Success(order);
        }

        public virtual async Task Update(Order order)
        {
            var qEntity = await _tableClient.GetEntityAsync<TableEntity>(nameof(Order), order.Id).ConfigureAwait(false);
			
            qEntity.Value[SerializedDataColumnName] = JsonConvert.SerializeObject(order);

            await _tableClient.UpdateEntityAsync(qEntity.Value,new ETag("*"));
		}
		
        /// <exception cref = "RequestFailedException" > Exception thrown if the entity doesn't exist.</exception>
        public virtual async Task<Order> Get(string id)
        {
            var tableEntity = await _tableClient.GetEntityAsync<TableEntity>(nameof(Order), id).ConfigureAwait(false);
			return JsonConvert.DeserializeObject<Order>(tableEntity.Value.GetString(SerializedDataColumnName))!;
		}

		public virtual async Task<List<OheicsStore>> GetStores()
		{
			return await _storesTableClient.QueryAsync<OheicsStore>().ToListAsync();
		}

		public async Task<Result<OheicsStore>> AddStore(OheicsStore store)
		{
			try
			{
				await _storesTableClient.AddEntityAsync(store);
			}
			catch (RequestFailedException ex)
			{
				return Result.Failure<OheicsStore>(ex.ErrorCode);
			}
			return Result.Success(store);
		}
	}
}
