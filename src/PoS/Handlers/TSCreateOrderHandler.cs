using System.Threading.Tasks;
using NServiceBus;
using Persistence;
using PoS.Contracts;
using PoS.Contracts.Commands;
using PoS.TransactionServices.Menus;
using PoS.TransactionServices.Orders;

namespace PoS.Handlers
{
	public class TSCreateOrderHandler : IHandleMessages<PrepareOrder>
	{
		private readonly Repository _repository;
		private readonly TransactionService _transactionService;
		public TSCreateOrderHandler(Repository repository, TransactionService transactionService)
		{
			_repository = repository;
			_transactionService = transactionService;
		}
		public async Task Handle(PrepareOrder message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);
			
			var request = new PostCheckRequest
			{

			};

			//await _transactionService.PostCheck(order.Items);
		}
	}
}
