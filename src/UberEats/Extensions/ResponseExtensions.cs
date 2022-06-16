using System.Collections.Generic;
using System.Linq;
using AggregatorIntegrator.Contracts;
using UberEats.Order;

namespace UberEats.Extensions
{
    internal static class ResponseExtensions
    {
        internal static AggregatorIntegrator.Contracts.Order AsOrder(this GetDetailsResponse response)
		{
			var order = AggregatorIntegrator.Contracts.Order.CreateOrder(
				response.id,
				response.type,
				//response.store.id,	//TODO: remove all hard coded values after testing!!!
				//response.store.external_reference_id,
				"1526",
				response.cart.items.Select(x =>
					new AggregatorIntegrator.Contracts.Order.Item(
						//x.id,
						"26387",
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
			foreach (var item in items)
			{
				modifiers.AddRange(item.selected_items.Select(x => 
													new AggregatorIntegrator.Contracts.Order.Item(
														x.id,
														x.price.unit_price.amount,
														x.quantity,
														new List<AggregatorIntegrator.Contracts.Order.Item>())
				));
			}
			return modifiers;
		}
	}
}
