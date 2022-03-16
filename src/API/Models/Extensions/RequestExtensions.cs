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

        public static Result<Order> AsOrder(this BoltOrderRequest request)
        {
	        return new Order(
		        request.order_id.ToString(),
		        "Order",
		        "1",
		        request.items.Select(x => new Order.Item(x.sku, x.total_item_price.value, x.qty)).ToList(),
				OrderStatus.Received
	        );
        }
    }
}
