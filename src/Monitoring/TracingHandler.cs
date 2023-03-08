using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using AggregatorIntegrator.Contracts.Events;
using Microsoft.ApplicationInsights;
using Monitoring.Contracts;
using NServiceBus;
using UberEats.Contracts.Events;
using pos = PoS.Contracts.Events;

namespace Monitoring
{
	internal class TracingHandler : IHandleMessages<LogItem>,
										IHandleMessages<OrderPlaced>,
										IHandleMessages<pos.OrderPlaced>,
										IHandleMessages<pos.OrderAbandoned>,

										IHandleMessages<OrderConfirmed>,
										IHandleMessages<OrderConfirmedFailed>,

										IHandleMessages<OrderDeclined>,
										IHandleMessages<OrderDeclinedFailed>,

										IHandleMessages<OrderCompleted>,

										IHandleMessages<OrderTimedOut>,
										IHandleMessages<UberOrderReceived>,
										IHandleMessages<UberOrderRetrievalFailed>

	{
		private readonly TelemetryClient _telemetryClient;

		public TracingHandler(TelemetryClient telemetryClient)
		{
			_telemetryClient = telemetryClient;
		}

		public Task Handle(LogItem message, IMessageHandlerContext context)
		{
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, message.AsDictionary());
			return Task.CompletedTask;
		}


		public Task Handle(OrderPlaced message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.Received, message.Aggregator);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}

		public Task Handle(OrderDeclined message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.Declined, message.Aggregator);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}

		public Task Handle(OrderDeclinedFailed message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.DeclineFailed, message.Aggregator);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}

		public Task Handle(OrderConfirmedFailed message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.ConfirmationFailed, message.Aggregator);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}

		public Task Handle(OrderCompleted message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.Complete, message.Aggregator);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}

		public Task Handle(pos.OrderPlaced message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.SentToPoS);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}

		public Task Handle(pos.OrderAbandoned message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.FailedSentToPoS);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}

		public Task Handle(OrderConfirmed message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.Confirmed, message.Aggregator);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}

		public Task Handle(OrderTimedOut message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.TimedOut, message.Aggregator);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());	
			return Task.CompletedTask;
		}

		public Task Handle(UberOrderReceived message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.Retrieved, OrderAggregator.UberEats);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}

		public Task Handle(UberOrderRetrievalFailed message, IMessageHandlerContext context)
		{
			var logItem = new LogItem(message.OrderId, message, OrderStatus.NotRetrieved, OrderAggregator.UberEats);
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, logItem.AsDictionary());
			return Task.CompletedTask;
		}
	}
}
