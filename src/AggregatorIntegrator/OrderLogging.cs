using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Microsoft.Extensions.Logging;
using Tracing.Contracts;

namespace AggregatorIntegrator
{
	public interface iOrderLogger
	{
		Task LogTraceAsync(OrderIdData orderIdData, object data, OrderStatus status, string sagaState, OrderAggregator aggregator);
		Task LogExceptionAsync(Exception ex, string errorInfo, OrderIdData orderIdData);
	}
	public class OrderLogging : iOrderLogger
	{
		private readonly ILogger<OrderLogging> _logger;

		public OrderLogging(ILogger<OrderLogging> logger)
		{
			_logger = logger;
		}

		public async Task LogTraceAsync(OrderIdData orderIdData, object data, OrderStatus status, string sagaState, OrderAggregator aggregator)
		{
			var logData = new
			{
				OrderId = orderIdData.OrderId,
				LogOrderId = orderIdData.LogOrderId,
				Status = status.ToString(),
				Aggregator = aggregator.ToString(),
				Data = data,
				Timestamp = DateTime.UtcNow
			};

			_logger.LogInformation("Order: {@LogData}", logData);

			await Task.WhenAll(
				PublishEvent(new OrderStatusChanged { OrderId = orderIdData.OrderId, OrderStatus = status }),
				PublishEvent(new LogItem(orderIdData.LogOrderId, data, status, sagaState, aggregator))
				);
		}

		private Task PublishEvent(object eventMessage)
		{
			return Task.CompletedTask;
		}

		public async Task LogExceptionAsync(Exception ex, string errorInfo, OrderIdData orderIdData)
		{
			var logData = new
			{
				OrderId = orderIdData.OrderId,
				Context = errorInfo,
				Exception = ex.Message,
				StackTrace = ex.StackTrace,
				TimeStamp = DateTime.UtcNow
			}; 
			_logger.LogError(ex, "Order Error: {@LogData}", logData);    
			await Task.WhenAll(
				PublishEvent(new LogItem(orderIdData.LogOrderId, logData, OrderStatus.Failure, "Error"))
				);
		}
	}
}
