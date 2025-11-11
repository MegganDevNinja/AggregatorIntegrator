using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using PoS.TransactionServices.DTO;
using static AggregatorIntegrator.Contracts.Order;

namespace API.Models.Extensions
{
	public static class RequestExtensions
	{
		private const char SkuSplit = '-';
		private const string MonetarySplit = ":";

		public static Result<Order> AsOrder(this MrDOrderRequest request)
		{
			var items = new List<Item>();
			var isTsStore = request.StoreId.Length > 4;
			foreach(var item in request.Items)
			{
				if (isTsStore)
				{
					for (var i = 1; i <= item.Quantity; i++)
					{
						items.AddRange(SetupOrderItems(item, isTsStore));
					}
				}
				else
				{
					items.AddRange(SetupOrderItems(item));
				}
			}

			var order = Order.CreateOrder(
				request.Id,
				nameof(OrderType.Delivery),
				request.StoreId,
				request.Total,
				items,
				OrderStatus.Received,
				OrderAggregator.MrD);

			order.AggregatorEndpoint = request.NotificationEndpoint;

			return order;
		}

		private static List<Item> SetupOrderItems(MrDItem item, bool isTsStore = false)
		{
			var isSkuSplit = item.Sku.Contains(SkuSplit);
			var isMonetarySplit = item.Sku.Contains(MonetarySplit);
			var price = isSkuSplit && isMonetarySplit ? decimal.Parse(item.Sku.Split(MonetarySplit)[1].Trim().Replace(",", ".")) : item.Price;

			return isSkuSplit
				? new List<Item> { AppendMainItemToOrder(item, isTsStore) }
				: new List<Item>
				{
					new Item(isSkuSplit && isMonetarySplit
					? item.Sku.Split(SkuSplit)[0].Split(MonetarySplit)[0]
					: isMonetarySplit
					? item.Sku.Split(MonetarySplit)[0]
					: item.Sku,
					isMonetarySplit
					? decimal.Parse(item.Sku.Split(MonetarySplit)[1].Trim().Replace(",", "."))
					: item.Price,
					isTsStore ? 1 : item.Quantity,
					item.Modifiers is not null
					? item.Modifiers.AsModifiers() : new List<Order.Item>(),
					isMainItem: item.Modifiers is not null,
					isComboMeal: isSkuSplit || item.IsKingSizeCombo || item.IsTwoForDeal || item.IsMegaKingBox)
				};

		}


		private static Item AppendMainItemToOrder(MrDItem meal, bool isTsStore)
		{
			var mealMainItem = meal.Sku.Split(SkuSplit)[1].Split(MonetarySplit)[0].Trim();
			var isMonetarySplit = meal.Sku.Contains(MonetarySplit);
			var isSkuSplit = meal.Sku.Contains(SkuSplit);
			var price = isSkuSplit && isMonetarySplit ? decimal.Parse(meal.Sku.Split(MonetarySplit)[1].Trim().Replace(",", ".")) : meal.Price;

			return new Order.Item(meal.Sku.Split('-')[0].Trim(), isMonetarySplit ? decimal.Parse(meal.Sku.Split(MonetarySplit)[1].Trim().Replace(",", ".")) : meal.Price, isTsStore ? 1 : meal.Quantity, meal.Modifiers is not null
				? meal.Modifiers.AsModifiers(quantity: meal.Quantity, isTsStore: isTsStore).Append(Order.MainItem(mealMainItem, isMonetarySplit ? decimal.Parse(meal.Sku.Split(MonetarySplit)[1].Trim().Replace(",", ".")) : meal.OrderingPrice))
				: new List<Order.Item> { Order.MainItem(mealMainItem, price) }, string.Empty, isMainItem: meal.Modifiers is not null, isComboMeal: meal.Sku.Contains(SkuSplit) ? true : false);
		}

		private static IEnumerable<Order.Item> AsModifiers(this MrDItem[] items, int quantity = 0, bool isKingCombo = false, bool isTsStore = false)
		{
			return items.Where(x => x != null)
							.Select(x =>
							{
								var isCondiment = x.Sku.Contains(Constants.MainItemCondimentsIdentifier);
								var identifierToReplace = x.Sku.Contains(Constants.MainItemCondimentsIdentifier)
								? Constants.MainItemCondimentsIdentifier
								: x.Sku.Contains(Constants.OptionsUniqunessIdentifier)
								? x.Sku.Substring(x.Sku.IndexOf("/*") != -1 ? x.Sku.IndexOf("/*") : x.Sku.Length)
								: x.Sku.Contains(Constants.MainItemIdentifier)
								? Constants.MainItemIdentifier
								: string.Empty;
								var isMonetarySplit = x.Sku.Contains(MonetarySplit);
								var isSkuSplit = x.Sku.Contains(SkuSplit);
								var price = isSkuSplit && isMonetarySplit ? decimal.Parse(x.Sku.Split(MonetarySplit)[1].Trim().Replace(",", ".")) : x.Price;
								

								var orderItem = new Order.Item(!string.IsNullOrEmpty(identifierToReplace) ? x.Sku.Replace(identifierToReplace, "")
									.RemoveAlphaCharacters().Split(MonetarySplit)[0].Trim() : x.Sku.RemoveAlphaCharacters().Split(MonetarySplit)[0].Trim(),
								   x.Sku.Contains(MonetarySplit)
								   ? decimal.Parse(x.Sku.Split(MonetarySplit)[1].Trim().Replace(",", "."))
								   : x.Price, 
								   isTsStore ? 1 : x.Quantity,
								   x.Modifiers is not null ? x.Modifiers.AsModifiers() : new List<Order.Item>(),
								   string.Empty,
								   x.Sku.Contains(Constants.MainItemIdentifier),
								   isCondiment,
								   x.Sku.Contains(Constants.MainItemIdentifier));

								return orderItem;
							});
		}



		private static IEnumerable<Order.Item> AsKioskModifiers(this MrDItem[] items)
		{
			return items.Where(x => x != null)
							.Select(x =>
							{
								var sku = x.Sku.Substring(0, 7);
				
								return new Order.Item(sku, x.OrderingPrice, x.Quantity,
								   x.Modifiers is not null ? x.Modifiers.AsKioskModifiers() : new List<Order.Item>(),
								   string.Empty,
								   x.Sku.Contains(Constants.MainItemIdentifier)
								   ? true
								   : false,
								   x.Sku.Contains(Constants.MainItemCondimentsIdentifier)
								   || x.Sku.Contains(Constants.SideItemCondimentsIdentifier));
							});
		}

		public static Result<Order> AsOrder(this BoltOrderRequest request) =>
			Order.CreateOrder(
				request.order_id.ToString(),
				request.order_type,
				"1526",
				0,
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
				request.Items.Select(x => x.Sku.Contains(SkuSplit)
					? AppendMainItemToOrder(x)
					: new Order.Item(x.Sku.Contains(SkuSplit) ? x.Sku.Split(SkuSplit)[0].Trim() : x.Sku.Substring(0, 7), 
					x.Price, 
					x.Quantity, 
					x.Modifiers is not null ? x.Modifiers.AsKioskModifiers() : new List<Order.Item>(), string.Empty, 
					x.Modifiers is not null ? true : false, 
					isComboMeal: x.Sku.Contains(SkuSplit) || x.IsKingSizeCombo || x.Modifiers.Any(modifier => modifier.Sku.Contains(Constants.MainItemIdentifier)))).ToList(),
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
				request.Items.Select(x => x.Sku.Contains(SkuSplit)
					? AppendMainItemToOrder(x)
					: new Order.Item(x.Sku.Contains(SkuSplit) ? x.Sku.Split(SkuSplit)[0].Trim() : x.Sku, x.Price, x.Quantity, x.Modifiers is not null ? x.Modifiers.AsKioskModifiers() : new List<Order.Item>(), string.Empty, x.Modifiers is not null ? true : false, isComboMeal: x.Sku.Contains(SkuSplit) ? true : false)).ToList(),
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
			
			var kioskMeal = new Order.Item(meal.Sku.Split('-')[0], meal.Price, meal.Quantity, meal.Modifiers is not null
				? meal.Modifiers.AsKioskModifiers().Append(Order.MainItem(mealMainItem, meal.OrderingPrice))
				: new List<Order.Item> { Order.MainItem(mealMainItem, meal.OrderingPrice) }, string.Empty, isMainItem: meal.Modifiers is not null, isComboMeal: meal.Sku.Contains(SkuSplit) ? true : false);

			return kioskMeal;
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
