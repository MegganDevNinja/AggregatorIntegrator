using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;

namespace API.Models.Extensions
{
	public static class RequestExtensions
	{
		private const char SkuSplit = '-';

		public static Result<Order> AsOrder(this MrDOrderRequest request)
		{

			var isKingCombo = request.Items.Any(x => x.Sku.Contains("1007074"));

			var order = Order.CreateOrder(
				request.Id,
				nameof(OrderType.Delivery),
				request.StoreId,
				request.Items.Select(x => x.Sku.Contains(SkuSplit) && request.Items.SelectMany(x => x.Modifiers ?? Enumerable.Empty<MrDItem>()).Count() < 10
					? AppendMainItemToOrder(x)
					: new Order.Item(x.Sku.Contains(SkuSplit) ? x.Sku.Split(SkuSplit)[0].Trim() : x.Sku, x.Price, x.Quantity, x.Modifiers is not null ? x.Modifiers.AsModifiers(x.Quantity, isKingCombo) : new List<Order.Item>(), string.Empty, x.Modifiers is not null ? true : false, isComboMeal: x.Sku.Contains(SkuSplit) ? true : false)).ToList(),
				OrderStatus.Received,
				OrderAggregator.MrD);

			order.AggregatorEndpoint = request.NotificationEndpoint;

			return order;
		}

		private static Order.Item AppendMainItemToOrder(MrDItem meal)
		{
			var mealMainItem = meal.Sku.Split(SkuSplit)[1];

			return new Order.Item(meal.Sku.Split('-')[0], meal.Price, meal.Quantity, meal.Modifiers is not null
				? meal.Modifiers.AsModifiers(meal.Quantity).Append(Order.MainItem(mealMainItem,meal.Quantity))
				: new List<Order.Item> { Order.MainItem(mealMainItem) }, string.Empty, isMainItem: meal.Modifiers is not null, isComboMeal: meal.Sku.Contains(SkuSplit) ? true : false);
		}

		private static IEnumerable<Order.Item> AsModifiers(this MrDItem[] items, int quantity = 0,bool isKingCombo = false)
		{
			var processedSkus = new HashSet<string>();
			return items.Where(x => x != null)
							.Select(x =>
							{
								var isCondiment = x.Sku.Contains(Constants.MainItemCondimentsIdentifier);
								var identifierToReplace = x.Sku.Contains(Constants.MainItemCondimentsIdentifier) ? Constants.MainItemCondimentsIdentifier :
														x.Sku.Contains(Constants.OptionsUniqunessIdentifier) ? x.Sku.Substring(x.Sku.IndexOf("/*") != -1 ? x.Sku.IndexOf("/*") : x.Sku.Length) : string.Empty;
								
								return new Order.Item(!string.IsNullOrEmpty(identifierToReplace) ? x.Sku.Replace(identifierToReplace, "").RemoveAlphaCharacters() : x.Sku.RemoveAlphaCharacters(), x.Price, x.Quantity,
								   x.Modifiers is not null ? x.Modifiers.AsModifiers() : new List<Order.Item>(),
								   string.Empty,
								   isKingCombo 
								   ? x.IsKingSizeCmbMainItem(x.Sku.Replace(identifierToReplace, "").Trim(), processedSkus)
								   ? true 
								   : false 
								   : false,
								   isCondiment);
							});
		}

		public static Result<Order> AsOrder(this BoltOrderRequest request) =>
			Order.CreateOrder(
				request.order_id.ToString(),
				request.order_type,
				"1526",
				request.items.Select(x => new Order.Item(x.sku, x.total_item_price.value, x.qty, x.options.AsModifiers(), string.Empty, false)).ToList(),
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
			var rowKey = Utilities.KioskSystemUniqueId.KioskUniqueId(request.OrderId, request.SessionId);

			var order = Order.CreateKioskOrder(
				rowKey,
				request.OrderType,
				request.StoreId,
				request.Items.Select(x => x.Sku.Contains(SkuSplit) && request.Items.Select(x => x.Modifiers ?? Enumerable.Empty<MrDItem>()).Count() < 10
					? AppendMainItemToOrder(x)
					: new Order.Item(x.Sku.Contains(SkuSplit) ? x.Sku.Split(SkuSplit)[0].Trim() : x.Sku, x.Price, x.Quantity, x.Modifiers is not null ? x.Modifiers.AsModifiers(isKingCombo: x.IsKingSizeCombo) : new List<Order.Item>(), string.Empty, 
					x.Modifiers is not null ? true : false, isComboMeal: x.Sku.Contains(SkuSplit) || x.IsKingSizeCombo ? true : false)).ToList(),
				OrderStatus.Received,
				OrderAggregator.Kiosk,
				request.Reference,
				request.Tenders.Select(x => new Order.Tender
				{
					TenderId = x.TenderId,
					Total = x.Total
				}).ToList(),
				request?.TableNumber,
				true);

			return order;
		}

		public static Result<Order> UpdateOrder(this KioskOrderRequest request, string rowKey)
		{
			var order = Order.UpdateKioskOrder(
				rowKey,
				request.OrderType,
				request.StoreId,
				request.Items.Select(x => x.Sku.Contains(SkuSplit) && request.Items.Select(x => x.Modifiers ?? Enumerable.Empty<MrDItem>()).Count() < 10
					? AppendMainItemToOrder(x)
					: new Order.Item(x.Sku.Contains(SkuSplit) ? x.Sku.Split(SkuSplit)[0].Trim() : x.Sku, x.Price, x.Quantity, x.Modifiers is not null ? x.Modifiers.AsModifiers() : new List<Order.Item>(), string.Empty, x.Modifiers is not null ? true : false, isComboMeal: x.Sku.Contains(SkuSplit) ? true : false)).ToList(),
				OrderStatus.Received,
				OrderAggregator.Kiosk,
				request.Reference,
				request.Tenders.Select(x => new Order.Tender
				{
					TenderId = x.TenderId,
					Total = x.Total
				}).ToList(),
				request?.TableNumber,
				true);

			return order;
		}

		private static Order.Item AppendMainItemToOrder(KioskItem meal)
		{
			var mealMainItem = meal.Sku.Split(SkuSplit)[1].Trim();
			
			var kiokMeal = new Order.Item(meal.Sku.Split('-')[0], meal.Price, meal.Quantity, meal.Modifiers is not null
				? meal.Modifiers.AsModifiers().Append(Order.MainItem(mealMainItem))
				: new List<Order.Item> { Order.MainItem(mealMainItem) }, string.Empty, isMainItem: meal.Modifiers is not null, isComboMeal: meal.Sku.Contains(SkuSplit) ? true : false);

			return kiokMeal;
		}



		private static IEnumerable<Order.Item> AsModifiers(this BoltOption[] items)
		{
			return items.Where(x => x != null).Select(x => new Order.Item(x.sku, x.total_item_price.value, x.qty, new List<Order.Item>(), string.Empty, false));
		}

		public static string RemoveAlphaCharacters(this string input)
		{
			return Regex.Replace(input, "[a-zA-Z]", string.Empty);
		}
	}
}
