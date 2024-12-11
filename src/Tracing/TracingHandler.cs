using System.Threading.Tasks;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NServiceBus;
using Tracing.Contracts;

namespace Tracing
{
	internal class TracingHandler : IHandleMessages<LogItem>
	{
		private readonly TelemetryClient _telemetryClient;
		private readonly ILogger _logger;

		public TracingHandler(TelemetryClient telemetryClient, ILogger<TracingHandler> logger)
		{
			_telemetryClient = telemetryClient;
			_logger = logger;
		}

		public Task Handle(LogItem message, IMessageHandlerContext context)
		{
			_logger.LogTrace($"Logging app event for order: {message.OrderId} LogItem: {JsonConvert.SerializeObject(message.AsDictionary())}");
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, message.AsDictionary());
			return Task.CompletedTask;
		}
	}
}
