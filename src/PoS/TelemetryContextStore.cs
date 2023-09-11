using System.Threading;

namespace PoS
{
	public class TelemetryContextStore
	{
		private static readonly AsyncLocal<string> OperationIdContext = new AsyncLocal<string>();

		public static string CurrentOperationId
		{
			get => OperationIdContext.Value;
			set => OperationIdContext.Value = value;
		}
	}
}
