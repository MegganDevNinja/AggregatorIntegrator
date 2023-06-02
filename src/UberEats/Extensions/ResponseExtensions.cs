using System;
using System.Collections.Generic;
using System.Linq;
using AggregatorIntegrator.Contracts;
using UberEats.Order;

namespace UberEats.Extensions
{
    internal static class ResponseExtensions
    {
		private const string SkuSplit = "-";

        internal static AggregatorIntegrator.Contracts.Order AsOrder(this GetDetailsResponse response)
		{
			var mainItem = response.cart.items.FirstOrDefault().selected_modifier_groups.FirstOrDefault().selected_items.ToList();
			
			//Add burger if meal
			AddMainItemToModifier(response, mainItem);

			if (response.brand == "UBER_EATS")
				response.store.id = "2331";
			var order = AggregatorIntegrator.Contracts.Order.CreateOrder(
				response.id,
				response.type,
				response.store.id,
				response.cart.items.FirstOrDefault().selected_modifier_groups.FirstOrDefault().selected_items.Select(x =>
					new AggregatorIntegrator.Contracts.Order.Item(
						mainItem.FirstOrDefault().external_data.Split('-')[0],
						x.price.unit_price.amount, 
						x.quantity, 
						x.selected_modifier_groups is not null ? x.selected_modifier_groups.AsModifiers() : new List<AggregatorIntegrator.Contracts.Order.Item>())).ToList(),
				OrderStatus.Received,
				OrderAggregator.UberEats);

			return order;
		}

		private static IEnumerable<AggregatorIntegrator.Contracts.Order.Item> AsModifiers(this Selected_Modifier_Groups[] items)
		{
			var modifiers = new List<AggregatorIntegrator.Contracts.Order.Item>();

			try
			{
				foreach (var item in items.Select(x => x.selected_items))
				{
					modifiers.AddRange(item.Select(x =>
														new AggregatorIntegrator.Contracts.Order.Item(
															x.external_data,
															x.price.unit_price.amount,
															x.quantity,
															new List<AggregatorIntegrator.Contracts.Order.Item>())));

					if (item.FirstOrDefault().selected_modifier_groups.Any())
					{
						foreach (var modifier in item.FirstOrDefault().selected_modifier_groups.FirstOrDefault().selected_items)
						{
							modifiers.FirstOrDefault().Modifiers.Append(new AggregatorIntegrator.Contracts.Order.Item(
								modifier.external_data,
								modifier.price.unit_price.amount,
								modifier.quantity,
								new List<AggregatorIntegrator.Contracts.Order.Item>())
							);
						}
					}
				}
			}
			catch(Exception ex)
			{
				
			}

			return modifiers;
		}

		private static void AddMainItemToModifier(GetDetailsResponse response, List<Selected_Items> mainItem)
		{
			var cartItemsList = response.cart.items.ToList();
			var modifiers = cartItemsList.FirstOrDefault().selected_modifier_groups.ToList().FirstOrDefault().selected_items.ToList().FirstOrDefault().selected_modifier_groups is not null
				? cartItemsList.FirstOrDefault().selected_modifier_groups.ToList().FirstOrDefault().selected_items.ToList().FirstOrDefault().selected_modifier_groups.ToList()
				: null;

			if (modifiers is not null && modifiers.Count() < 10 && mainItem.FirstOrDefault().external_data.Contains(SkuSplit))
			{
				modifiers.Add(new Selected_Modifier_Groups
				{
					selected_items = new Selected_Items[]
					{
					new Selected_Items
					{
						external_data = mainItem.FirstOrDefault().external_data.Split('-')[1],
						title = response.cart.items.FirstOrDefault().title,
						price = new Price
						{
							unit_price = new Unit_Price
							{
								amount = mainItem.FirstOrDefault().price.unit_price.amount
							}
						},
						quantity = 1
					}
					}.ToArray()
				});

				response.cart.items.FirstOrDefault().selected_modifier_groups.FirstOrDefault().selected_items.FirstOrDefault().selected_modifier_groups = modifiers.ToArray();
			}
		}
	}
}
