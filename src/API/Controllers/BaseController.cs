using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Common;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Monitoring.Contracts;
using Newtonsoft.Json;
using NServiceBus;

namespace API.Controllers
{
	[ApiController]
    [Route("[controller]")]
    public abstract class BaseController : ControllerBase
    {
        internal readonly IMessageSession _messageSession;
		internal readonly TelemetryClient _telemetryClient;
		internal readonly ILogger<BaseController> _logger;

        public BaseController(ILogger<BaseController> logger, IMessageSession messageSession, TelemetryClient telemetryClient)
        {
            _messageSession = messageSession;
			_telemetryClient = telemetryClient;
			_logger = logger;
        }

		protected T Log<T>(T request) where T : BaseOrderRequest
		{
			Task.Run(() =>
			{
				var logItem = new LogItem(request.Aggregator, request.OrderId, JsonConvert.SerializeObject(request), OrderStatus.Received);
				_telemetryClient.TrackTrace(TelemetryMarker.RequestData, logItem.AsDictionary());
			});

			return request;
		}
    }
}
