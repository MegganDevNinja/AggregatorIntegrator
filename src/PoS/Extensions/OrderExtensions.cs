using System;
using System.Collections.Generic;
using System.Linq;
using CSharpFunctionalExtensions;
using PoS.Contracts;

namespace PoS.Extensions
{
	public static class OrderExtensions
	{
		public static Result<Order> AsPoSOrder(this AggregatorIntegrator.Contracts.Order order)
		{
			try
			{
				var posOrder = new Order
				{
					StoreId = order.StoreId,
					AggregatorOrderId = order.Id,
					Items = order.Items.Select(x => new Order.Item()
					{
						Quantity = x.Quantity,
						ProductId = Convert.ToInt32(x.Sku),
						Modifiers = x.Modifiers.AsModifiers().ToList()
					}).ToList()
				};

				return posOrder;
			}
			catch(Exception ex)
			{
				return Result.Failure<Order>($"Error populating Pos Order: {ex.Message}");
			}
		}

		private static IEnumerable<Order.Item> AsModifiers(this IEnumerable<AggregatorIntegrator.Contracts.Order.Item> items)
		{
			return items.Where(x => x != null).Select(x => new Order.Item()
			{
				ProductId = Convert.ToInt32(x.Sku),
				Quantity = x.Quantity,
				Modifiers = x.Modifiers.AsModifiers().ToList()
			});
		}

		public static string GetOrderId(string orderId, string displayId) => !string.IsNullOrEmpty(displayId) ? displayId : orderId;
		
	}
}
