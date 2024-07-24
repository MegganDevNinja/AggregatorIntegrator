using System;
using System.Collections.Generic;
using System.Linq;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using UberEats.Menu;
using UberEats.Order;

namespace UberEats.Extensions
{
	internal static class ResponseExtensions
    {
		private const string SkuSplit = "-";

		internal static AggregatorIntegrator.Contracts.Order AsOrder(this GetDetailsResponse response)
		{
			var items = new List<AggregatorIntegrator.Contracts.Order.Item>();
			var meal = new Selected_Items();
			foreach (var item in response.cart.items)
			{
				meal = item.selected_modifier_groups.FirstOrDefault().selected_items.FirstOrDefault();
				//Add burger to meal
				AddMainItemToMeal(meal, item);
				
				items.Add(new AggregatorIntegrator.Contracts.Order.Item
					(
						meal.external_data.Split(SkuSplit)[0],
						Convert.ToDecimal(item.price.unit_price.formatted_amount),
						item.quantity,
						meal.selected_modifier_groups is not null 
						? meal.selected_modifier_groups.AsModifiers(meal.title, item.quantity) 
						: new List<AggregatorIntegrator.Contracts.Order.Item>(),
						meal.title,
						false,
						false,
						meal.external_data.Contains(SkuSplit) ? true : false
					));
			}

			var order = AggregatorIntegrator.Contracts.Order.CreateUberOrder(
				response.id,
				response.display_id,
				nameof(OrderType.Delivery),
				response.store.external_reference_id,
				items,
				OrderStatus.Received,
				OrderAggregator.UberEats,
				meal.title);

			return order;
		}

		private static void AddMainItemToMeal(Selected_Items meal, Order.Item item)
		{
			var modifiers = meal.selected_modifier_groups is not null ? meal.selected_modifier_groups.ToList() : null;

			if (modifiers is not null && modifiers.Count() < 10 && meal.external_data.Contains(SkuSplit))
			{
				modifiers.Add(new Selected_Modifier_Groups
				(
					new Selected_Items[]
					{
						new Selected_Items(
							meal.external_data.Split(SkuSplit)[1].Trim(),
							item.title,
							new Price(new Unit_Price(Convert.ToDecimal(0))),
							item.quantity
							)
					}.ToArray()

				));

				meal.selected_modifier_groups = modifiers.ToArray();
			}
		}

		private static IEnumerable<AggregatorIntegrator.Contracts.Order.Item> AsModifiers(this Selected_Modifier_Groups[] items, string mealTitle = "", int quantity = 0)
		{
			var modifiers = new List<AggregatorIntegrator.Contracts.Order.Item>();

			foreach (var item in items.Select(x => x.selected_items))
			{
				modifiers.AddRange(item.Select(x =>
													new AggregatorIntegrator.Contracts.Order.Item(
														x.external_data.Contains(SkuSplit) ? x.external_data.Split(SkuSplit)[0].Trim() : x.external_data,
														x.IsMainItem(mealTitle)
														? 0
														: Convert.ToDecimal(x.price.unit_price.formatted_amount),
														quantity,
														x.selected_modifier_groups is not null 
														? x.selected_modifier_groups.AsModifiers() 
														: new List<AggregatorIntegrator.Contracts.Order.Item>(),
														x.title,
														x.IsMainItem(mealTitle, x.id) ? true : false,
														x.external_data.Contains("condiment") ? true : false
														)));
			}
			
			return modifiers;
		}
	}
}
