
namespace Utilities
{
	public record KioskSystemUniqueId
	{
		public static string KioskUniqueId(string orderId, string storeId)
		{
			var uniqueId = $"{storeId}{((DateTimeOffset)DateTime.UtcNow.Date).ToUnixTimeSeconds()}";
			return $"{uniqueId}{Common.Constants.TableEntitySeperator}{orderId}";
		}
	}
}
