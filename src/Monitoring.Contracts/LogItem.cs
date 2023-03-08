using System.Collections.Generic;
using AggregatorIntegrator.Contracts;
using Newtonsoft.Json;
using NServiceBus;

namespace Monitoring.Contracts
{
	public class LogItem : IEvent
	{
		public LogItem(string orderId, object data, OrderStatus state, OrderAggregator? aggregator = null)
		{
			Aggregator = aggregator == null ? string.Empty : aggregator.ToString();
			Id = orderId;
			Data = data;
			State = state;
		}

		public string Aggregator { get; }
		public string Id { get; }
		public object Data { get; }
		public OrderStatus State { get; }

		public IDictionary<string, string> AsDictionary() =>
			new Dictionary<string, string>
			{
				{ nameof(Aggregator), Aggregator },
				{ nameof(Id), Id },
				{ nameof(Data), JsonConvert.SerializeObject(Data) },
				{ nameof(State), State.ToString() }
			};
	}
}
