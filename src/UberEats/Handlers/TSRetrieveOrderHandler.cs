//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using CSharpFunctionalExtensions;
//using NServiceBus;
//using Persistence;
//using UberEats.Contracts.Commands;
//using UberEats.Contracts.Events;
//using UberEats.Extensions;

//namespace UberEats.Handlers
//{
//	public class TSRetrieveOrderHandler : IHandleMessages<RetrieveOrder>
//	{
//		private readonly UberService _uberEatsService;
//		private readonly Repository _repository;

//		public TSRetrieveOrderHandler(UberService uberEatsService, Repository repository)
//		{
//			_uberEatsService = uberEatsService;
//			_repository = repository;
//		}

//		public async Task Handle(RetrieveOrder message, IMessageHandlerContext context)
//		{
//			await _uberEatsService.GetOrderDetails(message.Id)
//				.Tap(
//					async s =>
//					{
//						try
//						{
//							await _repository.Update(s.AsTSOrder());
//							await context.Publish(new UberOrderRetrieved
//							{
//								OrderId = message.Id,
//								StoreId = s.store.merchant_store_id,
//								DisplayId = s.display_id
//							});
//						}
//						catch (Exception ex)
//						{
//							await context.Publish(new UberOrderRetrievalFailed
//							{
//								OrderId = message.Id
//							});
//						}
//					})
//				.TapError(
//					async () =>
//					{
//						await context.Publish(new UberOrderRetrievalFailed
//						{
//							OrderId = message.Id
//						});
//					});
//		}
//	}
//}
