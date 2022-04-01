using System;
using System.Linq;
using NServiceBus;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Persistence;
using Order = PoS.Contracts.Order;
using System.Collections.Generic;

namespace PoS.Handlers
{
	internal class CreateOrderHandler : IHandleMessages<PlaceOrder>
	{
		private readonly OHEICSService _service;
		private readonly Repository _repository;

		public CreateOrderHandler(OHEICSService service, Repository repository)
		{
			_service = service;
			_repository = repository;
		}

		public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);

			var res = await _service.CreateOrder(order.AsPoSOrder());

			if (res.IsFailure)
			{
				await _repository.Update(order with { Status = OrderStatus.FailedSentToPoS });

				await context.Publish(new OrderAbandoned
				{
					OrderId = message.OrderId
				});
				return;
			}

			await _repository.Update(order with { Status = OrderStatus.SentToPoS });

			await context.Publish(new OrderPlaced
			{
				OrderId = message.OrderId,
				StoreId = order.StoreId
			});
		}
	}

	public static class Ext
	{
		public static Order AsPoSOrder(this AggregatorIntegrator.Contracts.Order order)
		{
			var posOrder = new Order
			{
				StoreId = order.StoreId,
				AggregatorOrderId = order.Id,
				Items = order.Items.Select(x => new Order.Item()
				{
					Quantity = x.Quantity,
					ProductId = Convert.ToInt16(x.Sku),
					Modifiers = x.Modifiers.AsModifiers().ToList()
				}).ToList()
			};

			return posOrder;
		}

		private static IEnumerable<Order.Item> AsModifiers(this IEnumerable<AggregatorIntegrator.Contracts.Order.Item> items)
		{
			return items.Where(x => x != null).Select(x => new Order.Item()
			{
				ProductId = Convert.ToInt16(x.Sku),
				Quantity = x.Quantity,
				Modifiers = x.Modifiers.AsModifiers().ToList()
			});
		}
	}
}
