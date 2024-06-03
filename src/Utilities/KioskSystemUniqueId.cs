
namespace Utilities
{
	public record KioskSystemUniqueId
	{
		public static string KioskUniqueI(string orderId, string storeId)
		{
			var uniqueId = $"{storeId}{((DateTimeOffset)DateTime.UtcNow.Date).ToUnixTimeSeconds()}";
			return $"{uniqueId}{Common.Constants.TableEntitySeperator}{orderId}";
		}
	}
}
