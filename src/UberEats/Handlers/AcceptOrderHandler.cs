using System.Threading.Tasks;
using NServiceBus;
using UberEats.Contracts.Commands;

namespace UberEats.Handlers
{
	internal class AcceptOrderHandler : IHandleMessages<AcceptOrder>
	{
		private readonly UberEatsService _uberEatsService;

		public AcceptOrderHandler(UberEatsService uberEatsService)
		{
			_uberEatsService = uberEatsService;
		}

		public async Task Handle(AcceptOrder message, IMessageHandlerContext context)
		{
			await _uberEatsService.OrderPlaced(message.OrderId);
		}
	}
}
