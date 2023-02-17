
namespace Utilities
{
	internal class UniqueId
	{
		private int lastNumber = 100000;

		public int Next()
		{
			return lastNumber++;
		}
	}
}
