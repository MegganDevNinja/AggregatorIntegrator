
namespace Utilities
{
	
	public class UniqueId
	{
		private int _lastNumber = 100000;
		private int _lastNumberSet = 200000;

		public int Next()
		{
			return _lastNumber++;
		}

		public int NextSet()
		{
			return _lastNumberSet++;
		}
	}
}
