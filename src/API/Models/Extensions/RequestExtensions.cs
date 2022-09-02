using System;
using System.Collections.Generic;
using System.Linq;
using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;

namespace API.Models.Extensions
{
	public static class RequestExtensions
	{
		private const char SkuSplit = '-';

		public static Result<Order> AsOrder(this MrDOrderRequest request)
		{
			var order = Order.CreateOrder(
				request.Id,
				request.Type,
				request.StoreId,
				request.Items.Select(x => x.Sku.Contains(SkuSplit)
					? new Order.Item(x.Sku.Split('-')[0], x.Price, x.Quantity, x.Modifiers is not null 
						? x.Modifiers.AsModifiers().Append(new Order.Item(x.Sku.Split(SkuSplit)[1], x.Price, x.Quantity,new List<Order.Item>())) 
						: new List<Order.Item>{ new (x.Sku.Split(SkuSplit)[1], x.Price, x.Quantity, new List<Order.Item>()) })
					: new Order.Item(x.Sku,x.Price, x.Quantity, x.Modifiers is not null ? x.Modifiers.AsModifiers() : new List<Order.Item>())).ToList(),
					OrderStatus.Received, OrderAggregator.MrD);

			order.AggregatorEndpoint = request.NotificationEndpoint;

			return order;
		}

		public static Result<Order> AsOrder(this BoltOrderRequest request) =>
			Order.CreateOrder(
				request.order_id.ToString(),
				request.order_type,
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
