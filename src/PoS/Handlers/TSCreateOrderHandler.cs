using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.Extensions;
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
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);
			try
			{
				var request = new PostCheckRequest
				{
					header = new Header
					{
						orgShortName = "BKS",
						locRef = "101015", //this needs to change, but for now this is our test lab
						rvcRef = 401, // this needs to change based on the aggregator
						orderTypeRef = message.Aggregator == OrderAggregator.Kiosk
						? order.TSOrderType
						: 4, //Delivery - this will always remain 4
						idempotencyId = "1dd1097e-f07f-439a-a03a-dba5658cc66a", //need to confirm where this value comes from
						checkEmployeeRef = 11033,//value for testing
						checkName = $"{message.Aggregator} : {OrderExtensions.GetOrderId(message.OrderId, message.DisplayId)}"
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
						condiments = order.Items.SelectMany(x => x.Modifiers.Where(x => x.IsCondiment))
						.Select(y => new Condiments
						{
							condimentId = Convert.ToInt32(y.Sku),
							name = y.Name,
							quantity = y.Quantity,
							unitPrice = y.Price,
							total = y.Price
						}).ToList()
					}
				} : new List<MenuItems>(),
					tenders = GetTenderDetails(order, message.Aggregator),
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
							//priceSequence = 3,
							total = order.Items.Select(x => x.Price).FirstOrDefault()
						},
						mainItem = order.Items.SelectMany(x => x.Modifiers.Where(y => y.IsMainItem && !y.IsDeviationFromRule).Select(item =>
						new MainItem
						{
							menuItemId = Convert.ToInt32(item?.Sku),
							name = item?.Name,
							quantity = item.Quantity,
							unitPrice = item.Price,
							condiments = order.Items.SelectMany(x => x.Modifiers
							.Where(y => y.IsCondiment)).Select(condiment => 
							new Condiments
							{
								condimentId = Convert.ToInt32(condiment.Sku),
								name = condiment.Name,
								quantity = condiment.Quantity,
								unitPrice = condiment.Price
							}).ToList()
						})).FirstOrDefault(),
						sideItems = order.Items.SelectMany(x => x.Modifiers.Where(x => !x.IsMainItem && !x.IsCondiment).Select(y =>
							new SideItems
							{
								menuItemId = Convert.ToInt32(y.Sku),
								name = y.Name,
								quantity = y.Quantity,
								unitPrice = y.Price,
								condiments = y.Modifiers.Where(x => x.IsCondiment)
								.Select(condiment => new Condiments
								{
									condimentId = Convert.ToInt32(condiment.Sku),
									name = condiment.Name,
									quantity = condiment.Quantity,
									unitPrice = condiment.Price
								}).ToList()
							}
						)).ToList()
					}
				} : new List<ComboMeals>()
				};
				await _transactionService.PostCheck(request, "BKS", "101015", "401");
			}
			catch (Exception ex)
			{

			}



		}

		private List<Tenders> GetTenderDetails(Order order, OrderAggregator aggregator)
		{

			if (order.Tenders is not null && order.Tenders.Any())
			{
				return order.Tenders.Select(x => new Tenders
				{
					tenderid = x.TenderId,
					name = aggregator.ToString(),
					total = x.Total,
					chargeddiptotal = 0,
					referencetext = default!
				}).ToList();
			}
			else
			{
				return new List<Tenders>
				{
					new Tenders
					{
						tenderid = aggregator == OrderAggregator.MrD ? 1005 : 1003,
						name = aggregator.ToString(),
						total = 0,
						chargeddiptotal = 0,
						referencetext = default!
					}
				};
			}

		}
	}
}
