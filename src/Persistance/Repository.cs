using AggregatorIntegrator.Contracts;
using Azure.Data.Tables;
using Common;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;

namespace Persistance
{
    public class Repository
    {
        public readonly TableClient _tableClient;

        public Repository(IOptions<Settings> options)
        {
            _tableClient = new TableClient(options.Value.StorageConnectionString, "CloudTable");
        }

        public async Task Add(Order order)
        {
            _tableClient.AddEntity(new TableEntity(nameof(Order), order.Id)
            {
                { nameof(order.OrderType), order.OrderType }
            });
        }

        public async Task Update(Order order)
        {
            var qEntity = await _tableClient.GetEntityAsync<TableEntity>(nameof(Order), order.Id).ConfigureAwait(false);

            qEntity.Value[nameof(order.Status)] = order.Status;

            await _tableClient.UpdateEntityAsync(qEntity.Value, qEntity.Value.ETag);
        }

        public async Task<Order> Get(string id)
        {
            var queryResultsFilter = _tableClient.QueryAsync<TableEntity>(ent => ent.PartitionKey == nameof(Order) && ent.RowKey == id).ConfigureAwait(false);
            var status = string.Empty;
            await foreach (var x in queryResultsFilter)
            {
                status = x.GetString(nameof(Order.Status));
            }

            return new Order
            {
                Id = id,
                Status = status
            };
        }
    }
}
