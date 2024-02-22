using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;

namespace API.OrderRouting
{
	public interface IOrderProcessService
	{
		Task ProcessOrder(Order order, Uri notificationEndpoint);
	}
}
