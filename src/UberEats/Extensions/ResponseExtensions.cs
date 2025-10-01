using System;
using System.Collections.Generic;
using System.Linq;
using AggregatorIntegrator.Contracts;
using Azure;
using Common;
using CSharpFunctionalExtensions;
using UberEats.Menu;
using UberEats.Order;

namespace UberEats.Extensions
{
	internal static class ResponseExtensions
	{
		private const string SkuSplit = "-";
		private const string MonetarySplit = ":";

		internal static AggregatorIntegrator.Contracts.Order AsOrder(this GetDetailsResponse response, bool isTsStore)
		{
			var items = new List<AggregatorIntegrator.Contracts.Order.Item>();
			var meal = new Selected_Items();
			var orderTotal = 0.0m;

			foreach (var item in response.cart.items)
			{
				orderTotal += item.price.total_price.PriceInRands;
				meal = item.selected_modifier_groups.FirstOrDefault().selected_items.FirstOrDefault();
				//Add burger to meal
				AddMainItemToMeal(meal, item, isTsStore);

				if (isTsStore)
				{
					for (var i = 1; i <= item.quantity; i++)
					{
						SetupOrderItems(items, meal, item, isTsStore);
					}
				}
				else
				{
					SetupOrderItems(items, meal, item);
				}

			}

			var order = AggregatorIntegrator.Contracts.Order.CreateUberOrder(
				response.id,
				response.display_id,
				nameof(OrderType.Delivery),
				response.store.merchant_store_id,
				orderTotal,
				items,
				OrderStatus.Received,
				OrderAggregator.UberEats,
				meal.title,
				!string.IsNullOrEmpty(response.cart.special_instructions) ? response.cart.special_instructions : string.Empty);

			return order;
		}

		private static void SetupOrderItems(List<AggregatorIntegrator.Contracts.Order.Item> items, Selected_Items? meal, Order.Item item, bool isTsStore = false)
		{
			var modifiers = new List<AggregatorIntegrator.Contracts.Order.Item>();

			if (meal.selected_modifier_groups is not null)
			{
				modifiers.AddRange(meal.selected_modifier_groups.AsModifiers(item.special_instructions));
			}


			if (!string.IsNullOrEmpty(item.special_instructions))
			{
				meal.selected_modifier_groups.AsModifiers(item.special_instructions);
				modifiers.Add(new AggregatorIntegrator.Contracts.Order.Item(
					"9253001",
					0,
					1,
					new List<AggregatorIntegrator.Contracts.Order.Item>(),
					item.special_instructions,
					false,
					true,
					false
				));
			}

			//items.Add(new AggregatorIntegrator.Contracts.Order.Item
			//         (
			//             meal.external_data.Contains(SkuSplit)
			//                 ? meal.external_data.Split(SkuSplit)[0].Trim()
			//                 : meal.external_data.Split(MonetarySplit)[0].Trim(),
			//             meal.price.base_unit_price.formatted_amount.Contains("-")
			//                 ? item.price.base_unit_price.FormattedAmount - meal.price.base_unit_price.FormattedAmount
			//                 : item.price.base_unit_price.FormattedAmount + meal.price.base_unit_price.FormattedAmount,
			//             isTsStore ? 1 : item.quantity,
			//             modifiers,
			//             meal.title,
			//             !string.IsNullOrEmpty(item.special_instructions),
			//             false,
			//             meal.external_data.Contains(SkuSplit),
			//	item.special_instructions
			//));

			items.Add(new AggregatorIntegrator.Contracts.Order.Item
						(
							meal.external_data.Contains(SkuSplit)
							? meal.external_data.Split(SkuSplit)[0].Trim()
							: meal.external_data.Split(MonetarySplit)[0].Trim(),
							meal.price.base_unit_price.formatted_amount.Contains("-")
							? item.price.base_unit_price.FormattedAmount - meal.price.base_unit_price.FormattedAmount
							: item.price.base_unit_price.FormattedAmount + meal.price.base_unit_price.FormattedAmount,
							isTsStore ? 1 : item.quantity,
							meal.selected_modifier_groups is not null
							? meal.selected_modifier_groups.AsModifiers(item.special_instructions)
							: new List<AggregatorIntegrator.Contracts.Order.Item>(),
							meal.title,
							false,
							false,
							meal.external_data.Contains(SkuSplit) ? true : false
						));
		}

		private static void AddMainItemToMeal(Selected_Items meal, Order.Item item, bool isTsStore)
		{
			var modifiers = meal.selected_modifier_groups is not null ? meal.selected_modifier_groups.ToList() : null;
			
			if (modifiers is not null && !meal.title.Contains("King Size") && !meal.title.Contains("Mega King Box") && meal.external_data.Contains(SkuSplit))
			{
				modifiers.Add(new Selected_Modifier_Groups
				(
					new Selected_Items[]
					{
						new Selected_Items(
							isTsStore
							? meal.external_data.Split(SkuSplit)[1].Trim().Split(MonetarySplit)[0].Trim()
							: meal.external_data.Split(SkuSplit)[1].Trim(),
							item.title,
							isTsStore
							? new Price(new Unit_Price(decimal.Parse(meal.external_data.Replace(",", ".").Split(MonetarySplit)[1].Trim())))
							: new Price(new Unit_Price(0)),
							isTsStore ? 1 : meal.quantity,
							true
							)
					}.ToArray()

				));

				meal.selected_modifier_groups = modifiers.ToArray();
			}
		}

		private static IEnumerable<AggregatorIntegrator.Contracts.Order.Item> AsModifiers(this Selected_Modifier_Groups[] items, string specialIntstructions)
		{
			//var modifiers = new List<AggregatorIntegrator.Contracts.Order.Item>();

			//foreach (var item in items.Select(x => x.selected_items))
			//{

			//	modifiers.AddRange(item.Select(x =>CreateOrderItem(specialIntstructions, x)));
			//}

			//return modifiers;

			private static IEnumerable<AggregatorIntegrator.Contracts.Order.Item> AsModifiers(this Selected_Modifier_Groups[] items)

		private static IEnumerable<AggregatorIntegrator.Contracts.Order.Item> AsModifiers(this Selected_Modifier_Groups[] items)
		{
			var modifiers = new List<AggregatorIntegrator.Contracts.Order.Item>();

			foreach (var item in items.Select(x => x.selected_items))
			{

				modifiers.AddRange(item.Select(x =>
						 new AggregatorIntegrator.Contracts.Order.Item(
						  x.external_data.Contains(SkuSplit) ? x.external_data.Split(SkuSplit)[0].Trim()
						  : x.external_data.Contains(MonetarySplit)
						  ? x.external_data.Split(MonetarySplit)[0].Trim().Replace(Constants.MainItemIdentifier, "")
						  : x.external_data.Replace(Constants.MainItemIdentifier, "").Trim(),
						  x.external_data.Contains(MonetarySplit)
						  ? decimal.Parse(x.external_data.Replace(",", ".").Split(MonetarySplit)[1].Trim())
						  : x.price.unit_price.amount,
						  x.quantity,
						  x.selected_modifier_groups is not null
						  ? x.selected_modifier_groups.AsModifiers()
						  : new List<AggregatorIntegrator.Contracts.Order.Item>(),
						  x.title,
						  x.IsMealMainItem || x.external_data.Contains(Constants.MainItemIdentifier),
						  x.external_data.Contains("condiment"),
						  x.external_data.Contains(Constants.MainItemIdentifier)
						  )));
			}

			return modifiers;
		}

		private static AggregatorIntegrator.Contracts.Order.Item CreateOrderItem(string specialIntstructions, Selected_Items x)
		{
			return new AggregatorIntegrator.Contracts.Order.Item(
																	x.external_data.Contains(SkuSplit) ? x.external_data.Split(SkuSplit)[0].Trim()
																	: x.external_data.Contains(MonetarySplit)
																	? x.external_data.Split(MonetarySplit)[0].Trim().Replace(Constants.MainItemIdentifier, "")
																	: x.external_data.Replace(Constants.MainItemIdentifier, "").Trim(),
																	x.external_data.Contains(MonetarySplit)
																	? decimal.Parse(x.external_data.Replace(",", ".").Split(MonetarySplit)[1].Trim())
																	: x.price.unit_price.amount,
																	x.quantity,
																	x.selected_modifier_groups is not null
																	? x.selected_modifier_groups.AsModifiers(specialIntstructions)
																	: new List<AggregatorIntegrator.Contracts.Order.Item>(),
																	x.title,
																	x.IsMealMainItem || x.external_data.Contains(Constants.MainItemIdentifier),
																	x.external_data.Contains("condiment") || !string.IsNullOrEmpty(specialIntstructions),
																	x.external_data.Contains(Constants.MainItemIdentifier)
																	);
		}
	}
}

