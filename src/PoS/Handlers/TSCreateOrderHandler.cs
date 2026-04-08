using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using NServiceBus;
using Persistence;
using PoS.Contracts.Commands;
using PoS.Contracts.Events;
using PoS.Exceptions;
using PoS.TransactionServices.Orders;
using ComboMeals = PoS.TransactionServices.Orders.ComboMeals;
using Condiments = PoS.TransactionServices.Orders.Condiments;
using MrDConfirmOrder = MrD.Contracts.Commands.ConfirmOrder;
using UberConfirmOrder = UberEats.Contracts.Commands.ConfirmOrder;

namespace PoS.Handlers
{
	public class TSCreateOrderHandler : IHandleMessages<TSPrepareOrder>
	{
		private readonly Repository _repository;
		private readonly TransactionService _transactionService;
		private readonly ILogger _logger;
		private readonly Settings _settings;

		public TSCreateOrderHandler(ILogger<TSCreateOrderHandler> logger, Repository repository, TransactionService transactionService, IOptions<Settings> settings)
		{
			_repository = repository;
			_transactionService = transactionService;
			_logger = logger;
			_settings = settings.Value;
		}
		public async Task Handle(TSPrepareOrder message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId).ConfigureAwait(false);
			_logger.LogTrace($"Retrieved order {message.OrderId} for TSPrepareOrder: {JsonConvert.SerializeObject(order)}");

			var request = await CreateOrderRequestAsync(message, context, order);

			if(request is not null)
			{
				var response = await _transactionService.PostCheckAsync(request, "BKS", order.StoreId, order.RvcRef.ToString());

				if (response.IsSuccess)
				{
					await context.Send(order.Aggregator switch
					{
						OrderAggregator.MrD => CreateMrDConfirmOrder(order, message),
						OrderAggregator.UberEats => UberConfirmOrder(order, message),
						_ => throw new NotSupportedException($"Unsupported aggregator: {order.Aggregator}")
					});
					return;
				}
				else
				{
					//Retry transient errors twice
					_ = context.MessageHeaders.TryGetValue(Headers.DelayedRetries, out var retries);
					_ = int.TryParse(retries, out var retryCount);

					if (!string.IsNullOrEmpty(response.Error) && _settings.RetryErrors.Any(err => response.Error.Contains(err, StringComparison.OrdinalIgnoreCase)) && retryCount <= 1)
					{
						_logger.LogError($"Transient error injecting Order: {message.OrderId} for Store: {order.StoreId} with error: {response.Error}. Retrying order attempt: {retryCount}");
						throw new ForceRetryException(response.Error);
					}

					//Abandon order for non-transient errors or if retry attempts are exhausted
					_logger.LogTrace($"Error injecting Order: {message.OrderId} for Store: {order.StoreId} with error: {response.Error}");
					await context.Publish(new OrderAbandoned
					{
						OrderId = message.OrderId,
						StoreId = order.StoreId,
						DisplayId = message.DisplayId,
						Error = response.Error
					});
					return;
				}
			}

			_logger.LogError($"Post Check request returned null for orderId {message.OrderId}");
		}

		private async Task<PostCheckRequest> CreateOrderRequestAsync(TSPrepareOrder message, IMessageHandlerContext context, Order order)
		{
			try
			{
				var request = new PostCheckRequest
				{
					header = new Header
					{
						orgShortName = "BKS",
						locRef = order.StoreId,
						rvcRef = order.RvcRef,
						orderTypeRef = 4,
						idempotencyId = Guid.NewGuid().ToString(),
						checkEmployeeRef = 11033,
						checkName = order.OrderDisplayId(message.DisplayId),
						guestCount = 1
					},
					menuItems = order.Items.Any(x => !x.IsComboMeal)
					? GetAlaCarteItems(order)
					: null,
					tenders = PopulateAggregatorTenders(order, message.Aggregator),
					comboMeals = order.Items.Any(x => x.IsComboMeal)
					? GetComboMeals(order)
					: null
				};

				return request;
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
				return null;
			}
		}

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
										}).ToList()
								}).ToList();
		}

		//MrD = 1005
		//Uber = 1003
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
	}
}
