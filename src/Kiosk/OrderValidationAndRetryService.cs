using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using CSharpFunctionalExtensions;
using Persistence;

namespace Kiosk
{
	public class OrderValidationAndRetryService
	{
		private readonly Repository _repository;
		public OrderValidationAndRetryService(Repository repository)
		{
			_repository = repository;
		}

		public async Task<Result<string>> ValidateOrder(Order order)
		{
			if(order.Status == OrderStatus.Complete.ToString())
			{
				return Result.Success("Order already injected");
			}

			return Result.Success("Order still in queue");
		}
	}
}
