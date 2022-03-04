using System;
using System.Linq;
using NServiceBus;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Persistence;
using Order = PoS.Contracts.Order;

namespace PoS.Handlers
{
    internal class CreateOrderHandler : IHandleMessages<CreateOrder>
    {
        private readonly OHEICSService _service;
        private readonly Repository _repository;

        public CreateOrderHandler(OHEICSService service, Repository repository)
        {
            _service = service;
            _repository = repository;
        }
        
        public async Task Handle(CreateOrder message, IMessageHandlerContext context)
        {
            
            var order = await _repository.Get(message.OrderId);
            
            var res = await _service.CreateOrder(new Order()
            {
                StoreId = order.StoreId,
                AggregatorOrderId = order.Id,
                Items = order.Items.Select(x => new Order.Item()
                {
                    Quantity = x.Quantity,
                    ProductId = Convert.ToInt16(x.Sku)
                }).ToList()
            });

            if (res.IsFailure)
            {
                await _repository.Update(order with { Status = OrderStatus.FailedSentToPoS });

                await context.Publish(new OrderFailed
                {
                    OrderId = message.OrderId
                });
                return;
            }

            await _repository.Update(order with { Status = OrderStatus.SentToPoS});

            await context.Publish(new OrderCreated
            {
                OrderId = message.OrderId,
				StoreId = order.StoreId
            });
        }
    }
}
