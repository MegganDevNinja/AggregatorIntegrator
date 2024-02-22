using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;

namespace API.OrderRouting
{
	public class TS2Process : IOrderProcessService
	{
		public async Task ProcessOrder(Order order, Uri notificationEndpoint)
		{
			
		}
	}
}
