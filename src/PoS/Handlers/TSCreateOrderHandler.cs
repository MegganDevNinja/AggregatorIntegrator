using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Orders;
using ComboMeals = PoS.TransactionServices.Orders.ComboMeals;
using Condiments = PoS.TransactionServices.Orders.Condiments;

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
			if (!Guid.TryParse(message.OrderId, out Guid result))
			{
				var order = await _repository.Get(message.OrderId).ConfigureAwait(false);

				var request = new PostCheckRequest
				{
					header = new Header
					{
						orgShortName = "BKS",
						locRef = "101015", //this needs to change, but for now this is our test lab
						rvcRef = 301, // this needs to change based on the aggregator
						orderTypeRef = 4, //Delivery - this will always remain 4
						idempotencyId = "1dd1097e-f07f-439a-a03a-dba5658cc66a", //need to confirm where this value comes from
						checkEmployeeRef = 11033 //value for testing
					},
					menuItems = !order.IsComboMeal ? new List<MenuItems>
				{
					new MenuItems
					{
						menuItemId = Convert.ToInt32(order.Items?.FirstOrDefault()?.Sku),
						definitionSequence = 1,
						name = order.Title,
						quantity = 1,
						unitPrice = order.Items.Select(x => x.Price).FirstOrDefault(),
						condiments = order.Items
									.SelectMany(x => x.Modifiers)
									.Select(item => new Condiments
									{
										condimentId = Convert.ToInt32(item.Sku),
										name = item.Name,
										quantity = item.Quantity,
										//priceSequence = 3,
										total = 0,
										unitPrice = item.Price
									}).ToList()
					}
				} : new List<MenuItems>(),

					tenders = new List<Tenders>
				{
					new Tenders
					{
						tenderid = 1005,
						name = "Mr Delivery",
						total = 0,
						chargeddiptotal = 0,
						referencetext = default!
					}
				},
					comboMeals = order.IsComboMeal ? new List<ComboMeals>
					{
						new ComboMeals
						{
							comboMealId = Convert.ToInt32(order.Items.FirstOrDefault().Sku),
							comboItem = new ComboItem
							{
								menuItemId = Convert.ToInt32(order.Items.FirstOrDefault().Sku),
								name = order.Title,
								quantity = order.Items.Select(x => x.Quantity).FirstOrDefault(),
								unitPrice = order.Items.Select(x => x.Price).FirstOrDefault(),
								total = order.Items.Select(x => x.Price).FirstOrDefault()
							},
							mainItem = order.Items.SelectMany(x => x.Modifiers.Where(y => y.IsMainItem).Select(item =>
								new MainItem
								{
									menuItemId = Convert.ToInt32(item?.Sku),
									name = item?.Name,
									quantity = item.Quantity,
									unitPrice = item.Price,
									condiments = order.Items.SelectMany(x => x.Modifiers.Where(y => y.IsMainCondiments).Select(x => new Condiments
									{
										condimentId = Convert.ToInt32(x.Sku),
										name = x.Name,
										quantity = x.Quantity,
										total = 0,
										unitPrice = item.Price
									}).ToList()).ToList()
								})).FirstOrDefault(),
							sideItems = order.Items.SelectMany(x => x.Modifiers.Where(x => !x.IsMainItem && !x.IsMainCondiments).Select(y =>
								new SideItems
								{
									menuItemId = Convert.ToInt32(y.Sku),
									name = y.Name,
									quantity = y.Quantity,
									unitPrice = y.Price,
									condiments =  y.Modifiers.Where(y => y.IsSideCondiments).Select(item => new Condiments
									{
										condimentId = Convert.ToInt32(item.Sku),
										name = item.Name,
										quantity = item.Quantity,
										total = 0,
										unitPrice = item.Price
									}).ToList()
								}
							)).ToList()
						}
					} : new List<ComboMeals>()
				};
				await _transactionService.PostCheck(request, "BKS", "101015", "301");
			}
		}
	}
}
