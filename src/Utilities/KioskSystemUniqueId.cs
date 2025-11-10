
namespace Utilities
{
	public record KioskSystemUniqueId
	{
		public static string KioskUniqueId(string orderId, string sessionId)
		{
			return $"{sessionId}{Common.Constants.TableEntitySeperator}{orderId}";
		}
	}
}
