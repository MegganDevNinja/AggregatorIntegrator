using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Common;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using PoS.TransactionServices.Orders;
using ComboMeals = PoS.TransactionServices.Orders.ComboMeals;
using Condiments = PoS.TransactionServices.Orders.Condiments;
using KioskConfirmOrder = Kiosk.Contracts.Commands.ConfirmOrder;
using MrDConfirmOrder = MrD.Contracts.Commands.ConfirmOrder;
using UberConfirmOrder = UberEats.Contracts.Commands.ConfirmOrder;

namespace PoS.Handlers
{
	public class TSCreateOrderHandler : IHandleMessages<TSPrepareOrder>
	{
		private readonly Repository _repository;
		private readonly TransactionService _transactionService;
		private readonly ILogger _logger;

		public TSCreateOrderHandler(ILogger<TSCreateOrderHandler> logger, Repository repository, TransactionService transactionService)
		{
			_repository = repository;
			_transactionService = transactionService;
			_logger = logger;
		}
		public async Task Handle(TSPrepareOrder message, IMessageHandlerContext context)
		{

			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);
			_logger.LogTrace($"Retrieved order {message.OrderId} for TSPrepareOrder: {JsonConvert.SerializeObject(order)}");

			var rvcRef = order.Aggregator switch
			{
				OrderAggregator.Kiosk => 701,
				OrderAggregator.MrD => 301,
				OrderAggregator.UberEats => 401
			};

			var orderType = message.Aggregator == OrderAggregator.Kiosk
				? order.TSOrderType
				: 4; //Delivery will always remain 4

			var request = new PostCheckRequest();

			try
			{
				request = new PostCheckRequest
				{
					header = new Header
					{
						orgShortName = "BKS",
						locRef = order.StoreId,
						rvcRef = rvcRef,
						orderTypeRef = orderType,
						idempotencyId = "1dd1097e-f07f-439a-a03a-dba5658cc66a", 
						checkEmployeeRef = 11033,
						checkName = order.ReceiptText(orderType, message.DisplayId).RemoveSystemUniqueness(),
						guestCount = 1
					},
					menuItems = order.Items.Any(x => !x.IsComboMeal)
					? GetAlaCarteItems(order)
					: null,
					comboMeals = order.Items.Any(x => x.IsComboMeal)
					? GetComboMeals(order)
					: null,
					extensions = new List<TransactionServices.Orders.Extensions>
					{
						new TransactionServices.Orders.Extensions
						{
							displayName = order.SpecialInstructions,
							options = new List<string>
							{
								"printOnDisplay",
								"printOnReceipt",
								"includeInApiResponse"
							}
						}
					},
					tenders = GetTenderDetails(order, message.Aggregator),
				};
			}
			catch (Exception ex)
			{
				_logger.LogTrace($"Error creating post check request for orderId {message.OrderId}, could not place order with TS: {ex.Message}");
				await context.Publish(new OrderAbandoned
				{
					OrderId = message.OrderId,
					StoreId = order.StoreId,
					DisplayId = message.DisplayId,
					Error = ex.Message
				});
				return;
			}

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


			await context.Send(order.Aggregator switch
			{
				OrderAggregator.Kiosk => CreateConfirmOrder(order, message),
				OrderAggregator.MrD => CreateMrDConfirmOrder(order, message),
				OrderAggregator.UberEats => UberConfirmOrder(order, message),
				_ => throw new NotSupportedException($"Unsupported aggregator: {order.Aggregator}")
			});
		}

		private KioskConfirmOrder CreateConfirmOrder(Order order, TSPrepareOrder message) => new KioskConfirmOrder
		{
			OrderId = message.OrderId,
			StoreId = order.StoreId,
			Reference = order.Reference
		};

		private MrDConfirmOrder CreateMrDConfirmOrder(Order order, TSPrepareOrder message) => new MrDConfirmOrder()
		{
			OrderId = message.OrderId,
			NotificationEndpoint = message.NotificationEndpoint,
			StoreId = order.StoreId,
			IsTsStore = true
		};

		private UberConfirmOrder UberConfirmOrder(Order order, TSPrepareOrder message) => new UberConfirmOrder
		{
			OrderId = message.OrderId,
			StoreId = order.StoreId,
			DisplayId = message.DisplayId,
			IsTsStore = true
		};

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
										unitPrice = 0,
										total = 0
									},
									mainItem = x.Modifiers.Where(x => x.IsMainItem).Select(item =>
									new MainItem
									{
										menuItemId = Convert.ToInt32(item?.Sku.Trim()),
										name = item?.Name,
										quantity = item.Quantity,
										unitPrice = item.Price,
										total = item.Price * item.Quantity,
										condiments = x.Modifiers.Where(m => m.IsCondiment).Any()
										? x.Modifiers.Where(m => m.IsCondiment)
											.Select(condiment => new Condiments
											{
												condimentId = Convert.ToInt32(condiment.Sku),
												name = condiment.Name,
												quantity = condiment.Quantity,
												unitPrice = condiment.Price,
												total = condiment.Price * condiment.Quantity
											}).ToList()
											: item.Modifiers.Where(m => m.IsCondiment)
											.Select(condiment => new Condiments
											{
												condimentId = Convert.ToInt32(condiment.Sku),
												name = condiment.Name,
												quantity = condiment.Quantity,
												unitPrice = condiment.Price,
												total = condiment.Price * condiment.Quantity
											}).ToList()
									}).FirstOrDefault() ?? new MainItem(),
									sideItems = x.Modifiers.Where(modifier => !modifier.IsMainItem && !modifier.IsCondiment).Select(y =>
									new SideItems
									{
										menuItemId = Convert.ToInt32(y.Sku),
										name = y.Name,
										quantity = y.Quantity,
										unitPrice = y.Price,
										total = y.Price * y.Quantity,
										condiments = y.Modifiers
														.Select(condiment => new Condiments
														{
															condimentId = Convert.ToInt32(condiment.Sku),
															name = condiment.Name,
															quantity = condiment.Quantity,
															unitPrice = condiment.Price,
															total = condiment.Price * condiment.Quantity
														}).ToList()
									}).ToList(),
									//extensions = new List<TransactionServices.Orders.Extensions>
									//{
									//	new TransactionServices.Orders.Extensions
									//	{
									//		displayName = x.SpecialInstructions,
									//		options = new List<string>
									//		{
									//			"printOnDisplay",
									//			"printOnReceipt",
									//			"includeInApiResponse"
									//		}
									//	}
									//},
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
									quantity = x.Quantity,
									unitPrice = x.Price,
									condiments = x.Modifiers.Where(x => x.IsCondiment)
										.Select(y => new Condiments
										{
											condimentId = Convert.ToInt32(y.Sku),
											name = y.Name,
											quantity = y.Quantity,
											unitPrice = y.Price,
											total = y.Price * y.Quantity
										}).ToList(),
									extensions = new List<TransactionServices.Orders.Extensions>
									{
										new TransactionServices.Orders.Extensions
										{
											displayName = x.SpecialInstructions,
											options = new List<string>
											{
												"printOnDisplay",
												"printOnReceipt",
												"includeInApiResponse"
											}
										}
									},
								}).ToList();
		}

		//Kiosk = 1009(card), 3(Wicode), 901(cash send)
		//MrD = 1005
		//Uber = 1003
		private List<Tenders> GetTenderDetails(Order order, OrderAggregator aggregator)
		{
			return aggregator switch
			{
				OrderAggregator.Kiosk => PopulateKioskTenders(order, aggregator),
				_ => PopulateAggregatorTenders(order, aggregator)
			};
		}

		private List<Tenders> PopulateAggregatorTenders(Order order, OrderAggregator aggregator)
		{
			return new List<Tenders>
				{
					new Tenders
					{
						tenderid = aggregator == OrderAggregator.MrD ? 1005 : 1003,
						name = aggregator.ToString(),
						total = order.OrderTotal,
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
						tenderid = 911,
						name = aggregator.ToString(),
						total = 0,
						chargeddiptotal = 0,
						referencetext = default!
					}
				};

		}
	}
}
