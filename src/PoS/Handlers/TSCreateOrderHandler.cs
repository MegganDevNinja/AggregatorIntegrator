using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Microsoft.Extensions.Logging;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using PoS.Exceptions;
using PoS.Extensions;
using PoS.OHEICS;
using PoS.TransactionServices.Orders;
using ComboMeals = PoS.TransactionServices.Orders.ComboMeals;
using Condiments = PoS.TransactionServices.Orders.Condiments;

namespace PoS.Handlers
{
	public class TSCreateOrderHandler : IHandleMessages<TSPrepareOrder>
	{
		private readonly Repository _repository;
		private readonly TransactionService _transactionService;
		private readonly ILogger _logger;
		private readonly List<string> _retryScenarios = new List<string>
		{
			"Time-out",
			"Timeout",
			"Unable to contact the restaurant"
		};

		public TSCreateOrderHandler(ILogger<TSCreateOrderHandler> logger, Repository repository, TransactionService transactionService)
		{
			_repository = repository;
			_transactionService = transactionService;
			_logger = logger;
		}
		public async Task Handle(TSPrepareOrder message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);
			var retryCount = context.MessageHeaders.TryGetValue("NServiceBus.Retries", out var retryCountString) ? int.Parse(retryCountString) : 0;
			var rvcRef = order.Aggregator switch
			{
				OrderAggregator.Kiosk => 701,
				OrderAggregator.MrD => 301,
				OrderAggregator.UberEats => 401
			};

			if (retryCount > 0)
			{
				var request = new PostCheckRequest
				{
					header = new Header
					{
						orgShortName = "BKS",
						locRef = order.StoreId, //this needs to change, but for now this is our test lab
						rvcRef = rvcRef, // this needs to change based on the aggregator
						orderTypeRef = message.Aggregator == OrderAggregator.Kiosk
						? order.TSOrderType
						: 4, //Delivery - this will always remain 4
						idempotencyId = "1dd1097e-f07f-439a-a03a-dba5658cc66a", //need to confirm where this value comes from
						checkEmployeeRef = 11033,//value for testing
						checkName = $"{message.Aggregator} : {OrderExtensions.GetOrderId(message.OrderId, message.DisplayId)}"
					},
					menuItems = order.Items.Any(x => !x.IsComboMeal)
					? GetAlaCarteItems(order)
					: new List<MenuItems>(),
					tenders = GetTenderDetails(order, message.Aggregator),
					comboMeals = order.Items.Any(x => x.IsComboMeal)
					? GetComboMeals(order)
					: new List<ComboMeals>()
				};

				//var response = await _transactionService.PostCheck(request, "BKS", "101015", "401");

				var response = await _transactionService.PostCheck(request, "BKS", order.StoreId, order.Aggregator == OrderAggregator.Kiosk ? "101" : "301");//(request, "BKS", "101015", "401"); //(request,"BKS", order.StoreId, order.Aggregator == OrderAggregator.Kiosk ? 101 : 301)

				if (!response.IsSuccess)
				{
					if (ShouldRetry(response.Error, retryCount))
					{
						throw new ForceRetryException();
					}
					else
					{
						await context.Publish(new OrderAbandoned
						{
							OrderId = message.OrderId,
							StoreId = order.StoreId,
							DisplayId = message.DisplayId,
							Error = response.Error,
						});
					}
					return;
				}
				// Implement next phase of Saga flow(Place Order) and retry logic
				await context.Publish(new OrderPlaced
				{
					OrderId = message.OrderId,
					StoreId = order.StoreId,
					//ConfirmationNumber = submittedOrder.Body.OrderConfirmationNumber, //Need to validate this?
					DisplayId = message.DisplayId
				});

			}
		}

		private static List<ComboMeals> GetComboMeals(Order order)
		{
			return order.Items
								.Where(x => x.IsComboMeal)
								.Select(x =>
								new ComboMeals
								{
									comboMealId = Convert.ToInt32(x.Sku),
									comboItem = new ComboItem
									{
										menuItemId = Convert.ToInt32(x.Sku),
										name = x.Name,
										quantity = x.Quantity,
										unitPrice = x.Price,
										total = x.Price
									},
									mainItem = x.Modifiers.Where(x => x.IsMainItem).Select(item =>
									new MainItem
									{
										menuItemId = Convert.ToInt32(item?.Sku),
										name = item?.Name,
										quantity = item.Quantity,
										unitPrice = item.Price,
										condiments = x.Modifiers.Where(x => x.IsCondiment)
										.Select(condiment => new Condiments
										{
											condimentId = Convert.ToInt32(condiment.Sku),
											name = condiment.Name,
											quantity = condiment.Quantity,
											unitPrice = condiment.Price
										}).ToList()
									}).FirstOrDefault(),
									sideItems = x.Modifiers.Where(x => !x.IsMainItem && !x.IsCondiment).Select(y =>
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
									}).ToList(),
								}).ToList();
		}

		private static List<MenuItems> GetAlaCarteItems(Order order)
		{
			return order.Items.Where(x => !x.IsComboMeal)
								.Select(x => new MenuItems
								{
									menuItemId = Convert.ToInt32(x.Sku),
									definitionSequence = 1,
									name = x.Name,
									quantity = 1,
									unitPrice = x.Price,
									condiments = x.Modifiers.Where(x => x.IsCondiment)
										.Select(y => new Condiments
										{
											condimentId = Convert.ToInt32(y.Sku),
											name = y.Name,
											quantity = y.Quantity,
											unitPrice = y.Price,
											total = y.Price
										}).ToList()
								}).ToList();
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

		private bool ShouldRetry(string error, int retryCount)
		{
			return _retryScenarios.Any(x => error.Contains(x, StringComparison.OrdinalIgnoreCase)) && retryCount < 2;
		}
	}
}
