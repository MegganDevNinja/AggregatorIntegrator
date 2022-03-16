using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using API;
using API.Models;
using Functional.Tests.Mocks.PoS;
using Microsoft.AspNetCore.Mvc.Testing;
using Persistence;
using Xunit;
using static Functional.Tests.TestFactories;

namespace Functional.Tests.MrD
{
	public class Process
	{
		private readonly WebApplicationFactory<Program> _apiFactory;
		private readonly Repository _repository;
		private readonly WebApplicationFactory<WorkflowHost.Program> _workflowFactory;
		private readonly MrDOrderRequest _orderWithSingleItem = OrderWithSingleItemRequest();

		public Process()
		{
			_apiFactory = WebApplicationWithTestConfig<Program>();
			_repository = CreateTestRepository();
			_workflowFactory = WebApplicationWithTestConfig<WorkflowHost.Program>();

			_ = _apiFactory.CreateClient();
			_ = _workflowFactory.CreateClient();
		}

		[Fact]
		public async Task MrDCreatesOrderWithSingleItem()
		{
			using var posServer = new Server()
				.WithStartSession()
				.WithGetCategoryAndStartOrder()
				.WithGetBasketAddProduct()
				.WithCalculateTotal()
				.WithPlaceOrder();

			var apiClient = _apiFactory.CreateClient().WithBasicAuthentication();

			var orderRequest = await apiClient.PostAsync("/MrD", _orderWithSingleItem.CreateStringContent());
			Assert.True(orderRequest.IsSuccessStatusCode);

			var status = OrderStatus.Received.ToString();
			while (status != OrderStatus.SentToPoS.ToString())
			{
				await Task.Delay(1000);
				var order = await _repository.Get(_orderWithSingleItem.Id).ConfigureAwait(false);
				status = order.Status.ToString();
			}

			Assert.Equal(OrderStatus.SentToPoS.ToString(), status);
		}

		[Fact]
		public async Task MrUpdateNotificationSuccess()
		{
			using var mrD = new Mocks.MrD.Server()
				.WithAuthentication()
				.UpdateNotificationSucceeds();

			using var posServer = new Server()
				.WithStartSession()
				.WithGetCategoryAndStartOrder()
				.WithGetBasketAddProduct()
				.WithCalculateTotal()
				.WithPlaceOrder();

			var apiClient = _apiFactory.CreateClient().WithBasicAuthentication();

			var orderRequest = await apiClient.PostAsync("/MrD", _orderWithSingleItem.CreateStringContent());
			Assert.True(orderRequest.IsSuccessStatusCode);

			await mrD.WaitForRequest("/pos/notification/store");

			var status = OrderStatus.Received.ToString();
			while (status != OrderStatus.SentToPoS.ToString())
			{
				await Task.Delay(1000);
				var order = await _repository.Get(_orderWithSingleItem.Id).ConfigureAwait(false);
				status = order.Status.ToString();
			}
			
			Assert.Equal(OrderStatus.SentToPoS.ToString(), status);
		}

		[Fact]
		public async Task MrUpdateNotificationFails()
		{
			using var mrD = new Mocks.MrD.Server()
				.WithAuthentication()
				.UpdateNotificationFails();

			using var posServer = new Server()
				.WithStartSession()
				.WithGetCategoryAndStartOrder()
				.WithGetBasketAddProduct()
				.WithCalculateTotal()
				.WithPlaceOrder();

			var apiClient = _apiFactory.CreateClient().WithBasicAuthentication();

			var orderRequest = await apiClient.PostAsync("/MrD", _orderWithSingleItem.CreateStringContent());
			Assert.True(orderRequest.IsSuccessStatusCode);

			await mrD.WaitForRequest("/pos/notification/store");

			var order = await _repository.Get(_orderWithSingleItem.Id).ConfigureAwait(false);
			Assert.Equal(OrderStatus.SentToPoS, order.Status);

		}

		private static MrDOrderRequest OrderWithSingleItemRequest()
		{
			var orderId = Guid.NewGuid().ToString();
			var storeId = "3";
			return new MrDOrderRequest()
			{
				Id = orderId,
				Items = new List<MrDItem>()
				{
					new ()
					{
					   Price = 10,
					   Quantity = 1,
					   Sku = "5001"
					}
				},
				Notes = "None",
				NotificationEndpoint = new Uri($"http://localhost:6010/pos/notification/store/${storeId}/order/${orderId}"),
				StoreId = storeId,
				Total = 10,
				Type = "UnSure"
			};
		}
	}
}
