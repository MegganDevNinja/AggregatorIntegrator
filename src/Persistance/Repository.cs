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
            await _tableClient.AddEntityAsync(new TableEntity(nameof(order), order.Id)
            {
                { nameof(order.OrderType), order.OrderType }
            });
        }
    }
}
