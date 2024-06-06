
namespace Utilities
{
	public record KioskSystemUniqueId
	{
		public static string KioskUniqueId(string orderId,string sessionId)
		{
			return $"{orderId}{Common.Constants.TableEntitySeperator}{sessionId}";
		}
	}
}
