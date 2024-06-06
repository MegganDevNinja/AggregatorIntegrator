using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Common;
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
			var rvcRef = order.Aggregator switch
			{
				OrderAggregator.Kiosk => 701,
				OrderAggregator.MrD => 301,
				OrderAggregator.UberEats => 401
			};

			var orderId = RemoveSystemUniqueness(order.Id);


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
					checkName = message.Aggregator == OrderAggregator.Kiosk && !(order.TableNumber == null) ? $"{message.Aggregator} : {OrderExtensions.GetOrderId(orderId, message.DisplayId)}(Tbl:{order?.TableNumber})"
						: $"{message.Aggregator} : {OrderExtensions.GetOrderId(orderId, message.DisplayId)}"
				},
				menuItems = order.Items.Any(x => !x.IsComboMeal)
				? GetAlaCarteItems(order)
				: new List<MenuItems>(),
				tenders = GetTenderDetails(order, message.Aggregator),
				comboMeals = order.Items.Any(x => x.IsComboMeal)
				? GetComboMeals(order)
				: new List<ComboMeals>()
			};

			var response = await _transactionService.PostCheck(request, "BKS", order.StoreId, rvcRef.ToString());

			if (!response.IsSuccess)
			{
				_logger.LogTrace($"Error injecting Order: {message.OrderId} for Store: {order.StoreId}. Aggregator: {message.Aggregator} with error: {response.Error}");
				await context.Publish(new OrderAbandoned
				{
					OrderId = message.OrderId,
					StoreId = order.StoreId,
					DisplayId = message.DisplayId,
					Error = response.Error,
				});

				return;
			}

			await context.Publish(new OrderPlaced
			{
				OrderId = message.OrderId,
				StoreId = order.StoreId,
				DisplayId = message.DisplayId
			});
		}

		private string RemoveSystemUniqueness(string id)
		{
			return id.Contains(Constants.TableEntitySeperator) ? id.Substring(id.IndexOf(Constants.TableEntitySeperator)+1) : id;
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
		//Kiosk = 1009(card), 3(Wicode), 901(cash send)
		//MrD = 1005
		//Uber = 1003

		private List<Tenders> GetTenderDetails(Order order, OrderAggregator aggregator)
		{

			var test = aggregator switch
			{
				OrderAggregator.Kiosk => PopulateKioskTenders(order, aggregator),
				_ => PopulateAggregatorTenders(order, aggregator)
			};

			return test;

		}

		private List<Tenders> PopulateAggregatorTenders(Order order, OrderAggregator aggregator)
		{
			return new List<Tenders>
				{
					new Tenders
					{
						tenderid = aggregator == OrderAggregator.MrD ? 1005 : 1003,
						name = aggregator.ToString(),
						total = order.Total,
						chargeddiptotal = 0,
						referencetext = default!
					}
				};
		}

		private List<Tenders> PopulateKioskTenders(Order order, OrderAggregator aggregator)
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

			return new List<Tenders>
				{
					new Tenders
					{
						tenderid = 901,
						name = aggregator.ToString(),
						total = 0,
						chargeddiptotal = 0,
						referencetext = default!
					}
				};

		}
	}
}
