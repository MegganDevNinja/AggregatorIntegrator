using System.Threading.Tasks;
using NServiceBus;
using UberEats.Contracts.Commands;

namespace UberEats.Handlers
{
	internal class DeclineOrderHandler : IHandleMessages<UberDeclineOrder>
	{
		private readonly UberEatsService _uberEatsService;

		public DeclineOrderHandler(UberEatsService uberEatsService)
		{
			_uberEatsService = uberEatsService;
		}

		public async Task Handle(UberDeclineOrder message, IMessageHandlerContext context)
		{
			await _uberEatsService.OrderFailed(message.OrderId);
		}
	}
}
