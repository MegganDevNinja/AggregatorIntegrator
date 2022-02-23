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
            return new Order(
                request.Id, 
                request.Type, 
                request.StoreId,
                request.Items.Select(x => new Order.Item(x.Sku, x.Price, x.Quantity)).ToList(),
                OrderStatus.Received);
        }

        public static Result<BoltPlaceOrder> AsOrder(this BoltOrderRequest request)
        {
            return new BoltPlaceOrder
            {

            };
        }
    }
}
