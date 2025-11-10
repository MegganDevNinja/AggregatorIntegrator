using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Common;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Tracing.Contracts;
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
				if (Enum.TryParse(typeof(OrderAggregator), request.Aggregator, out var aggregator))
				{
					var logItem = new LogItem(request.OrderId, JsonConvert.SerializeObject(request), OrderStatus.Received, aggregator: (OrderAggregator?)aggregator);
					_telemetryClient.TrackTrace($"{TelemetryMarker.RequestData} for order {request.OrderId}", logItem.AsDictionary());
				}
				else 
				{
					throw new ArgumentOutOfRangeException(nameof(request.Aggregator));
				}
			});

			return request;
		}
    }
}
