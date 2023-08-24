using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AggregatorIntegrator
{
	public record OrderIdData
	{
		public string OrderId { get; }
		public string LogOrderId
		{
			get => _logOrderId ?? OrderId;
		}

		private string? _logOrderId;

		public OrderIdData(string orderId)
		{
			OrderId = orderId;
		}

		public OrderIdData(string orderId, string displayId)
		{
			OrderId = orderId;
			_logOrderId = displayId;
		}
	}
}
