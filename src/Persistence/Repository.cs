using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Azure;
using Azure.Data.Tables;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Persistence.Entities;

namespace Persistence
{
	public class Repository
	{
		private readonly TableClient _tableClient;
		private readonly TableClient _storesTableClient;
		private readonly TableClient _storeHoursTableClient;
		private readonly TableServiceClient _tableServiceClient;
		private const string SerializedDataColumnName = "data";
		private readonly ILogger<Repository> _logger;

		protected Repository() { }

		public Repository(IOptions<Settings> options, TableServiceClient tableServiceClient, ILogger<Repository> logger)
		{
			_tableClient = new TableClient(options.Value.StorageConnectionString, Constants.OrdersTableName);
			_storesTableClient = new TableClient(options.Value.StorageConnectionString, Constants.StoresTableName);
			_storeHoursTableClient = new TableClient(options.Value.StorageConnectionString, Constants.StoreHoursTableName);
			_tableServiceClient = tableServiceClient ?? throw new ArgumentNullException(nameof(tableServiceClient));
			_logger = logger;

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

		//public virtual async Task Update(Order order)
		//{

		//	var qEntity = await _tableClient.GetEntityAsync<TableEntity>(nameof(Order), order.Id).ConfigureAwait(false);

		//	qEntity.Value[SerializedDataColumnName] = JsonConvert.SerializeObject(order);

		//	await _tableClient.UpdateEntityAsync(qEntity.Value, new ETag("*"), TableUpdateMode.Merge);
		//}

		public virtual async Task Update(Order order)
		{

			const int MaxRetries = 3;
			int retryCount = 0;
			bool success = false;

			while (!success && retryCount < MaxRetries)
			{
				try
				{
					var qEntity = await _tableClient.GetEntityAsync<TableEntity>(nameof(Order), order.Id).ConfigureAwait(false);

					qEntity.Value[SerializedDataColumnName] = JsonConvert.SerializeObject(order);

					await _tableClient.UpdateEntityAsync(qEntity.Value, qEntity.Value.ETag, TableUpdateMode.Merge).ConfigureAwait(false);

					success = true;
				}
				catch (RequestFailedException ex) when (ex.Status == 412)
				{
					retryCount++;

					if (retryCount == MaxRetries)
					{
						_logger.LogError($"Failed to update Order: {order.Id} after {MaxRetries} retries.");
						throw; // Give up after max retries
					}

					_logger.LogError($"ETag conflict for Order: {order.Id}, retrying ({retryCount}/{MaxRetries})...");
				}
				catch(Exception ex) 
				{
					_logger.LogError($"Critical Exception: {ex.Message} for Order Id: {order.Id}");
					throw; // Give up after max retries
				}
			}
		}

		public async Task UpdateFieldAsync(string orderId, string propertyName, object value)
		{
			var response = await _tableClient.GetEntityAsync<TableEntity>(nameof(Order), orderId).ConfigureAwait(false);
			var entity = response.Value;

			if (!entity.ContainsKey(SerializedDataColumnName))
				throw new InvalidOperationException($"Column '{SerializedDataColumnName}' not found in entity {orderId}");

			var rawJson = entity[SerializedDataColumnName]?.ToString();
			if (string.IsNullOrWhiteSpace(rawJson))
				throw new InvalidOperationException($"JSON in column '{SerializedDataColumnName}' is null or empty");

			var jsonObj = JObject.Parse(rawJson);

			var currentValue = jsonObj[propertyName]?.ToString();
			if (currentValue == value?.ToString())
			{
				_logger.LogTrace($"No change detected for Order {orderId} field '{propertyName}', skipping update.");
				return;
			}

			jsonObj[propertyName] = JToken.FromObject(value);

			entity[SerializedDataColumnName] = jsonObj.ToString(Formatting.None);

			_logger.LogTrace($"Updating field '{propertyName}' to '{value}' for Order {orderId}");

			await _tableClient.UpdateEntityAsync(entity, entity.ETag, TableUpdateMode.Merge).ConfigureAwait(false);
		}

		public async Task UpdateStoreOpeningHoursAsync(string storeId, string propertyName, object value)
		{
			var response = await _storeHoursTableClient.GetEntityAsync<TableEntity>(nameof(StoreHours), storeId).ConfigureAwait(false);
			var entity = response.Value;

			var jsonObj = JObject.Parse(entity.ToString());

			var currentValue = jsonObj[propertyName]?.ToString();
			if (currentValue == value?.ToString())
			{
				_logger.LogTrace($"No change detected for Order {storeId} field '{propertyName}', skipping update.");
				return;
			}

			jsonObj[propertyName] = JToken.FromObject(value);

			entity[SerializedDataColumnName] = jsonObj.ToString(Formatting.None);

			_logger.LogTrace($"Updating field '{propertyName}' to '{value}' for Order {storeId}");

			await _storeHoursTableClient.UpdateEntityAsync(entity, entity.ETag, TableUpdateMode.Merge).ConfigureAwait(false);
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

		public async Task<Result<OheicsStore>> UpsertStore(OheicsStore store)
		{
			try
			{
				await _storesTableClient.UpsertEntityAsync(store);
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

		public async Task<Result<T>> Get<T>(string id) where T : class, ITableEntity
		{
			var client = _tableServiceClient.GetTableClient(typeof(T).Name);

			try
			{
				var tableEntity = await client.GetEntityIfExistsAsync<T>(nameof(T), id).ConfigureAwait(false);
				if (tableEntity.HasValue)
				{
					return Result.Success(tableEntity.Value)!;
				}
				else
				{
					return Result.Failure<T>("Entity not found.");
				}
			}
			catch (RequestFailedException ex)
			{
				return Result.Failure<T>(ex.ErrorCode);
			}
		}

		public async Task<Result<Response>> Add<T>(T data) where T : class, ITableEntity
		{
			var client = _tableServiceClient.GetTableClient(typeof(T).Name);
			await client.CreateIfNotExistsAsync();
			Response response;
			try
			{

				response = await client.AddEntityAsync(data);
			}
			catch (RequestFailedException ex)
			{
				return Result.Failure<Response>(ex.ErrorCode);
			}

			return Result.Success(response);
		}

		public async Task<Result<Response>> Update<T>(T data) where T : class, ITableEntity
		{
			var client = _tableServiceClient.GetTableClient(typeof(T).Name);

			Response response;
			try
			{
				response = await client.UpsertEntityAsync(data);
			}
			catch (RequestFailedException ex)
			{
				return Result.Failure<Response>(ex.ErrorCode);
			}

			return Result.Success(response);
		}
	}
}
