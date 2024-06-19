using AggregatorIntegrator.Contracts;

namespace Common
{
	public static class OrderHelper
	{
		public static string RemoveSystemUniqueness(this string orderId)
		{
			return orderId.Contains(Constants.TableEntitySeperator) ? orderId.Substring(orderId.IndexOf(Constants.TableEntitySeperator) + 1) : orderId;
		}
	}
}
