using System;
using System.Collections.Generic;
using System.Linq;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using static PoS.TransactionServices.Menus.MenuSummariesResponse;

namespace API.Models.Extensions
{
	public static class RequestExtensions
	{
		private const char SkuSplit = '-';

		public static Result<Order> AsOrder(this MrDOrderRequest request)
		{
			var order = Order.CreateOrder(
				request.Id,
				nameof(OrderType.Delivery),
			request.StoreId,
				string.Empty,
				request.Items.Any(x => x.Sku.Contains(SkuSplit)) ? true : false,
				request.Items.Select(x => x.Sku.Contains(SkuSplit)
					? AppendMainItemToOrder(x)
					: new Order.Item(string.Empty, x.Modifiers is not null ? true : false, x.Sku, x.Price, x.Quantity, x.Modifiers is not null ? x.Modifiers.AsModifiers() : new List<Order.Item>())).ToList(),
					OrderStatus.Received, OrderAggregator.MrD);

			order.AggregatorEndpoint = request.NotificationEndpoint;

			return order;
		}

		private static Order.Item AppendMainItemToOrder(MrDItem meal)
		{
			var mealMainItem = meal.Sku.Split(SkuSplit)[1];

			return new Order.Item(string.Empty, true, meal.Sku.Split('-')[0], meal.Price, meal.Quantity, meal.Modifiers is not null
				? meal.Modifiers.AsModifiers().Append(Order.MainItem(mealMainItem))
				: new List<Order.Item> { Order.MainItem(mealMainItem) });
		}

		private static IEnumerable<Order.Item> AsModifiers(this MrDItem[] items)
		{
			return items.Where(x => x != null)
							.Select(x =>
								{
									var isCondiment = x.Sku.Contains(Constants.MainItemCondimentsIdentifier);
									
									return new Order.Item(string.Empty, false, x.Sku.Replace(Constants.MainItemCondimentsIdentifier, ""), x.Price, x.Quantity,
									   x.Modifiers is not null ? x.Modifiers.AsModifiers() : new List<Order.Item>(),
									   isCondiment,
									   x.Sku.Contains(Constants.SecondaryItemCondimentsIdentifier));
								});
		}

		public static Result<Order> AsOrder(this BoltOrderRequest request) =>
			Order.CreateOrder(
				request.order_id.ToString(),
				request.order_type,
				"1526",
				"",
				false,
				request.items.Select(x => new Order.Item(string.Empty, false, x.sku, x.total_item_price.value, x.qty, x.options.AsModifiers())).ToList(),
				OrderStatus.Received,
				OrderAggregator.Bolt);

		public static Result<Order> AsOrder(this UberEatsOrderRequest request)
		{
			try
			{
				return Order.InitializeOrder(
					request.Metadata.ResourceId,
					nameof(OrderType.Delivery),
					OrderStatus.Received,
					OrderAggregator.UberEats);
			}
			catch (ArgumentException exception)
			{
				return Result.Failure<Order>(exception.Message);
			}
		}

		public static Result<Order> AsOrder(this KioskOrderRequest request)
		{
			var order = Order.CreateKioskOrder(
				request.Id,
				nameof(OrderType.Collection),
				request.StoreId,
				string.Empty,
				request.Items.Any(x => x.Sku.Contains(SkuSplit)) ? true : false,
				request.Items.Select(x => x.Sku.Contains(SkuSplit)
					? AppendMainItemToOrder(x)
					: new Order.Item(string.Empty, false, x.Sku, x.Price, x.Quantity, x.Modifiers is not null ? x.Modifiers.AsModifiers() : new List<Order.Item>())).ToList(),
				OrderStatus.Received,
				OrderAggregator.Kiosk,
				request.Reference);

			return order;
		}

		private static Order.Item AppendMainItemToOrder(KioskItem meal)
		{
			var mealMainItem = meal.Sku.Split(SkuSplit)[1];

			return new Order.Item(string.Empty, false, meal.Sku.Split('-')[0], meal.Price, meal.Quantity, meal.Modifiers is not null
				? meal.Modifiers.AsModifiers().Append(Order.MainItem(mealMainItem))
				: new List<Order.Item> { Order.MainItem(mealMainItem) });
		}



		private static IEnumerable<Order.Item> AsModifiers(this BoltOption[] items)
		{
			return items.Where(x => x != null).Select(x => new Order.Item(string.Empty, false, x.sku, x.total_item_price.value, x.qty, new List<Order.Item>()));
		}
	}
}
