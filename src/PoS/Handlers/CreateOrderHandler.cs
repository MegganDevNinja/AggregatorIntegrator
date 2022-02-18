using NServiceBus;
using Persistance;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using System.Threading.Tasks;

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
            // make call to OHEICS here and respond accordingly
            await _repository.Update(new AggregatorIntegrator.Contracts.Order { Id = message.OrderId, Status = AggregatorIntegrator.Contracts.OrderStatus.SentToPoS.ToString() });
            var res = await _service.CreateOrder();

            if (res.IsFailure)
            {
                await _repository.Update(new AggregatorIntegrator.Contracts.Order { Id = message.OrderId, Status = AggregatorIntegrator.Contracts.OrderStatus.FailedSentToPoS.ToString() });

                await context.Publish(new OrderFailed
                {
                    OrderId = message.OrderId
                });
                return;
            }

            await _repository.Update(new AggregatorIntegrator.Contracts.Order { Id = message.OrderId, Status = AggregatorIntegrator.Contracts.OrderStatus.SentToPoS.ToString() });

            await context.Publish(new OrderCreated
            {
                OrderId = message.OrderId
            });
        }
    }
}
