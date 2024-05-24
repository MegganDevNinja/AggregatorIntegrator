using System;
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
using Persistence.Entities;

namespace Persistence
{
	public class Repository
    {
        private readonly TableClient _tableClient;
		private readonly TableClient _storesTableClient;
		private readonly TableServiceClient _tableServiceClient;
        private const string SerializedDataColumnName = "data";

		protected Repository() { }

        public Repository(IOptions<Settings> options, TableServiceClient tableServiceClient)
        {
            _tableClient = new TableClient(options.Value.StorageConnectionString, Constants.OrdersTableName);
			_storesTableClient = new TableClient(options.Value.StorageConnectionString, Constants.StoresTableName);
			_tableServiceClient = tableServiceClient ?? throw new ArgumentNullException(nameof(tableServiceClient));

		}

        public async Task<Result<Order>> Add(Order order)
        {
			try
			{
				var uniqueId = $"{order.StoreId}{((DateTimeOffset)DateTime.UtcNow.Date).ToUnixTimeSeconds()}";
				var rowKey = $"{uniqueId}{Constants.TableEntitySeperator}{order.Id}";

				await _tableClient.AddEntityAsync(new TableEntity(nameof(Order), order.Aggregator == OrderAggregator.Kiosk ? rowKey : order.Id)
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
			var uniqueId = $"{order.StoreId}{((DateTimeOffset)DateTime.UtcNow.Date).ToUnixTimeSeconds()}";
			var rowKey = $"{uniqueId}{Constants.TableEntitySeperator}{order.Id}";

			var qEntity = await _tableClient.GetEntityAsync<TableEntity>(nameof(Order), order.Aggregator == OrderAggregator.Kiosk ? rowKey : order.Id).ConfigureAwait(false);
			
            qEntity.Value[SerializedDataColumnName] = JsonConvert.SerializeObject(order);

            await _tableClient.UpdateEntityAsync(qEntity.Value,new ETag("*"));
		}
		
        /// <exception cref = "RequestFailedException" > Exception thrown if the entity doesn't exist.</exception>
        public virtual async Task<Order> Get(string id)
        {

            var tableEntity = await _tableClient.GetEntityAsync<TableEntity>(nameof(Order), id).ConfigureAwait(false);
			return JsonConvert.DeserializeObject<Order>(tableEntity.Value.GetString(SerializedDataColumnName))!;
		}

		public async Task<Result<Order>> GetOrder(Order order)
		{
			var tableEntity = await _tableClient.GetEntityAsync<TableEntity>(nameof(Order), order.Id).ConfigureAwait(false);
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

		public async Task<Result<List<T>>> Get<T>() where T : class, ITableEntity
		{
			var client = _tableServiceClient.GetTableClient(typeof(T).Name);
			List<T> results = new List<T>();

			try
			{
				await foreach (var entity in client.QueryAsync<T>())
				{
					results.Add(entity);
				}
			}
			catch (RequestFailedException ex)
			{
				return Result.Failure<List<T>>(ex.ErrorCode);
			}

			return Result.Success(results);
		}
	}
}
