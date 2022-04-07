using System.Collections.Generic;
using System.Linq;
using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;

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
                request.Items.Select(x => new Order.Item(x.Sku, x.Price, x.Quantity, x.Modifiers.AsModifiers())).ToList(),
                OrderStatus.Received);
        }

        public static Result<Order> AsOrder(this BoltOrderRequest request)
        {
	        return new Order(
		        request.order_id.ToString(),
		        "Order",
		        "1",
		        request.items.Select(x => new Order.Item(x.sku, x.total_item_price.value, x.qty, x.options.AsModifiers())).ToList(),
				OrderStatus.Received
	        );
		}

		public static Result<Order> AsOrder(this UberEatsOrderRequest request)
		{
			return new Order(
				request.Metadata.ResourceId,
				request.EventType,
				request.EventId,
				new List<Order.Item>(),
				OrderStatus.Received);
		}

		private static IEnumerable<Order.Item> AsModifiers(this MrDItem[] items)
		{
			return items.Where(x => x != null).Select(x => new Order.Item(x.Sku, x.Price, x.Quantity, x.Modifiers.AsModifiers()));
		}

		private static IEnumerable<Order.Item> AsModifiers(this BoltOption[] items)
		{
			return items.Where(x => x != null).Select(x => new Order.Item(x.sku, x.total_item_price.value, x.qty, new List<Order.Item>()));
		}
	}
}
