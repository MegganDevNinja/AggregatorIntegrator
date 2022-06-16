using System;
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
			var order = Order.CreateOrder(
				request.Id,
				request.Type,
				request.StoreId,
				request.Items.Select(x => 
					new Order.Item(x.Sku, x.Price, x.Quantity, x.Modifiers is not null ? x.Modifiers.AsModifiers() : new List<Order.Item>())).ToList(),
				OrderStatus.Received,
				OrderAggregator.MrD);

			order.AggregatorEndpoint = request.NotificationEndpoint;

			return order;
		}

		public static Result<Order> AsOrder(this BoltOrderRequest request) =>
			Order.CreateOrder(
				request.order_id.ToString(),
				request.order_type.ToString(),
				//request.provider_id,
				"1526",
				request.items.Select(x => new Order.Item(x.sku, x.total_item_price.value, x.qty, x.options.AsModifiers())).ToList(),
				OrderStatus.Received,
				OrderAggregator.Bolt);

		public static Result<Order> AsOrder(this UberEatsOrderRequest request)
		{
			try
			{
				return Order.InitializeOrder(
					request.Metadata.ResourceId,
					request.EventType,
					OrderStatus.Received,
					OrderAggregator.UberEats);
			}
			catch (ArgumentException exception)
			{
				return Result.Failure<Order>(exception.Message);
			}
		}

		private static IEnumerable<Order.Item> AsModifiers(this MrDItem[] items)
		{
			return items.Where(x => x != null)
							.Select(x => 
								new Order.Item(x.Sku, x.Price, x.Quantity, x.Modifiers is not null ? x.Modifiers.AsModifiers() : new List<Order.Item>()));
		}

		private static IEnumerable<Order.Item> AsModifiers(this BoltOption[] items)
		{
			return items.Where(x => x != null).Select(x => new Order.Item(x.sku, x.total_item_price.value, x.qty, new List<Order.Item>()));
		}
	}
}
