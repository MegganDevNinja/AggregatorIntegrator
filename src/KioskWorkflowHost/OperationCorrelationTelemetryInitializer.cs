using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.Extensibility;
using PoS;

namespace WorkflowHost
{
	public class OperationCorrelationTelemetryInitializer : ITelemetryInitializer
	{
		public void Initialize(ITelemetry telemetry)
		{
			if (string.IsNullOrEmpty(telemetry.Context.Operation.Id))
			{
				telemetry.Context.Operation.Id = TelemetryContextStore.CurrentOperationId;
			}
		}
	}
}
