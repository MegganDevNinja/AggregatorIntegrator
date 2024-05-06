//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using AggregatorIntegrator.Contracts;
//using UberEats.Order;

//namespace UberEats.Extensions
//{
//	internal static class TSResponseExtensions
//	{
//		private const string SkuSplit = "-";

//		internal static AggregatorIntegrator.Contracts.Order AsTSOrder(this GetDetailsResponse response)
//		{
//			var items = new List<AggregatorIntegrator.Contracts.Order.Item>();
//			var meal = new Selected_Items();
//			foreach (var item in response.cart.items)
//			{
//				meal = item.selected_modifier_groups.FirstOrDefault().selected_items.FirstOrDefault();
//				//Add burger to meal
//				AddMainItemToMeal(meal, item.title);

//				items.Add(new AggregatorIntegrator.Contracts.Order.Item
//					(
//						meal.title,
//						false,
//						meal.external_data.Split(SkuSplit)[0],
//						item.price.unit_price.amount,
//						item.quantity,
//						meal.selected_modifier_groups is not null ? meal.selected_modifier_groups.AsModifiers() : new List<AggregatorIntegrator.Contracts.Order.Item>()
//					));
//			}

//			var order = AggregatorIntegrator.Contracts.Order.CreateTSUberOrder(
//				response.id,
//				response.display_id,
//				nameof(OrderType.Delivery),
//				response.store.external_reference_id,
//				meal.title,
//				items.Any(x => x.Modifiers.Any()) ? true : false,
//				items,
//				OrderStatus.Received,
//				OrderAggregator.UberEats);

//			return order;
//		}

//		private static void AddMainItemToMeal(Selected_Items meal, string title)
//		{
//			var modifiers = meal.selected_modifier_groups is not null ? meal.selected_modifier_groups.ToList() : null;

//			if (modifiers is not null && modifiers.Count() < 10 && meal.external_data.Contains(SkuSplit))
//			{
//				modifiers.Add(new Selected_Modifier_Groups
//				(
//					new Selected_Items[]
//					{
//						new Selected_Items(
//							meal.external_data.Split(SkuSplit)[1].Trim(),
//							title,
//							new Price(new Unit_Price(meal.price.unit_price.amount)),
//							meal.quantity
//							)
//					}.ToArray()

//				));

//				meal.selected_modifier_groups = modifiers.ToArray();
//			}
//		}

//		private static IEnumerable<AggregatorIntegrator.Contracts.Order.Item> AsModifiers(this Selected_Modifier_Groups[] items)
//		{
//			var modifiers = new List<AggregatorIntegrator.Contracts.Order.Item>();

//			foreach (var item in items.Select(x => x.selected_items))
//			{
//				modifiers.AddRange(item.Select(x =>
//													new AggregatorIntegrator.Contracts.Order.Item(
//														x.title,
//														x.title.Contains("Meal") ? true : false,
//														x.external_data,
//														x.price.unit_price.amount,
//														x.quantity,
//														x.selected_modifier_groups is not null ? x.selected_modifier_groups.AsModifiers() : new List<AggregatorIntegrator.Contracts.Order.Item>())));
//			}

//			return modifiers;
//		}
//	}
//}

