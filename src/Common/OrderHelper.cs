using AggregatorIntegrator.Contracts;

namespace Common
{
	public static class OrderHelper
	{
		public static string RemoveSystemUniqueness(this string orderId)
		{
			return orderId.Contains(Constants.TableEntitySeperator) ? orderId.Substring(orderId.IndexOf(Constants.TableEntitySeperator) + 1) : orderId;
		}

		public static string StripKioskOrdernumber(this string orderId, OrderAggregator aggregator)
		{
			return aggregator == OrderAggregator.Kiosk ? orderId.Substring(0, orderId.Length - 4) : orderId;
		}
	}
}
