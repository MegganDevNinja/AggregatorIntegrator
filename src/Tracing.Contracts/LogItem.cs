using System.Collections.Generic;
using AggregatorIntegrator.Contracts;
using Newtonsoft.Json;
using NServiceBus;

namespace Tracing.Contracts
{
	public class LogItem : IEvent
	{

		public LogItem(string orderId, object data, OrderStatus status, string sagaState = "", OrderAggregator? aggregator = null)
		{
			Aggregator = aggregator == null ? string.Empty : aggregator.ToString();
			OrderId = orderId;
			Data = data;
			Status = status;
			SagaState = sagaState;
		}

		public string Aggregator { get; }
		public string OrderId { get; }
		public object Data { get; }
		public OrderStatus Status { get; }
		public string SagaState { get; }

		public IDictionary<string, string> AsDictionary() =>
			new Dictionary<string, string>
			{
				{ nameof(SagaState), SagaState },
				{ nameof(Aggregator), Aggregator },
				{ nameof(OrderId), OrderId },
				{ nameof(Data), JsonConvert.SerializeObject(Data) },
				{ nameof(Status), Status.ToString() }
			};
	}
}
