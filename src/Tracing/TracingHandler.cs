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

		public TracingHandler(TelemetryClient telemetryClient)
		{
			_telemetryClient = telemetryClient;
		}

		public Task Handle(LogItem message, IMessageHandlerContext context)
		{
			_telemetryClient.TrackEvent(TelemetryMarker.Tracking, message.AsDictionary());
			return Task.CompletedTask;
		}
	}
}
