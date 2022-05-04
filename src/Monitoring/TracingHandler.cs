using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Commands;
using AggregatorIntegrator.Contracts.Events;
using Microsoft.ApplicationInsights;
using Monitoring.Contracts;
using NServiceBus;
using Persistence;
using PoS.Contracts.Events;

namespace Monitoring
{
	internal class TracingHandler : IHandleMessages<LogItem>,
										IHandleMessages<PlaceOrder>, 
										IHandleMessages<AggregatorIntegrator.Contracts.Events.OrderPlaced>, 
										IHandleMessages<OrderAbandoned>,
										IHandleMessages<OrderCompleted>
	{
		private readonly TelemetryClient _telemetryClient;
		private readonly Repository _repository;

		public TracingHandler(TelemetryClient telemetryClient, Repository repository)
		{
			_telemetryClient = telemetryClient;
			_repository = repository;
		}

		public Task Handle(LogItem message, IMessageHandlerContext context)
		{
			_telemetryClient.TrackTrace(TelemetryMarker.Tracking, message.AsDictionary());
			return Task.CompletedTask;
		}

		public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId);
			var logItem = new LogItem(order.Aggregator.ToString(), message.OrderId, order, OrderStatus.Ingested);
			_telemetryClient.TrackTrace(TelemetryMarker.Tracking, logItem.AsDictionary());
		}

		public async Task Handle(OrderAbandoned message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId);
			var logItem = new LogItem(order.Aggregator.ToString(), message.OrderId, order, OrderStatus.FailedSentToPoS);
			_telemetryClient.TrackTrace(TelemetryMarker.Tracking, logItem.AsDictionary());
		}

		public async Task Handle(OrderCompleted message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId);
			var logItem = new LogItem(order.Aggregator.ToString(), message.OrderId, order, OrderStatus.Complete);
			_telemetryClient.TrackTrace(TelemetryMarker.Tracking, logItem.AsDictionary());
		}

		public async Task Handle(AggregatorIntegrator.Contracts.Events.OrderPlaced message, IMessageHandlerContext context)
		{
			var order = await _repository.Get(message.OrderId);
			var logItem = new LogItem(order.Aggregator.ToString(), message.OrderId, order, OrderStatus.SentToPoS);
			_telemetryClient.TrackTrace(TelemetryMarker.Tracking, logItem.AsDictionary());
		}
	}
}
