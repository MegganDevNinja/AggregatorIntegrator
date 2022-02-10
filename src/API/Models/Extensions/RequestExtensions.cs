using AggregatorIntegrator.Contracts;
using Bolt.Contracts.Commands;
using CSharpFunctionalExtensions;
using System.Linq;

namespace API.Models.Extensions
{
    public static class RequestExtensions
    {
        public static Result<Order> AsOrder(this MrDOrderRequest request)
        {
            return new Order
            {
                Id = request.Id,
                OrderType = request.Type,
                Notes = request.Notes,
                AggregatorEndpoint = request.NotificationEndpoint,
                StoreId = request.StoreId,
                Total = request.Total,
                Items = request.Items.Select(x => new Order.Item
                {
                    Price = x.Price,
                    Quantity = x.Quantity,
                    Sku = x.Sku
                }).ToList()
            };
        }

        public static Result<BoltPlaceOrder> AsOrder(this BoltOrderRequest request)
        {
            return new BoltPlaceOrder
            {

            };
        }
    }
}
