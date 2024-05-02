using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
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
					header = new Header
					{
						orgShortName = "BKS",
						locRef = "101015",
						rvcRef = 301,
						orderTypeRef = 4,
						idempotencyId = "1dd1097e-f07f-439a-a03a-dba5658cc66a",
						checkEmployeeRef = 11033
					},
					menuItems = new List<MenuItems>
					{
						new MenuItems
						{
							menuItemId = Convert.ToInt32(order.Items.FirstOrDefault().Sku),
							name = "WHOPPER® Meal",
							quantity = 1,
							unitPrice = order.Items.Select(x => x.Price).FirstOrDefault()
						}
					},
					//comboMeals = new List<ComboMeals>
					//{
					//	new ComboMeals
					//	{
					//		comboMealId = Convert.ToInt32(order.Items.FirstOrDefault().Sku),
					//		comboItem = new List<ComboItem>
					//		{
					//			new ComboItem
					//			{
					//				menuItemId = Convert.ToInt32(order.Items.Select(x => x.Modifiers.Select(x => x.Sku).FirstOrDefault()).FirstOrDefault()),
					//				name = "Triple WHOPPER® with Cheese Medium Meal",
					//				quantity = 1,
					//				unitPrice = order.Items.Select(x => x.Price).FirstOrDefault()
					//			}
					//		}

					//	}
					//}
				};
			
			

			await _transactionService.PostCheck(request, "BKS", "101015", "301");
		}
	}
}
