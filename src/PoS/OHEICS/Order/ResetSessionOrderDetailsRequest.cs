namespace PoS.OHEICS.Order
{
	internal class ResetSessionOrderDetailsRequest
	{
		public Session session { get; set; } = default!;
		public RequestBody request { get; set; } = default!;

		public class RequestBody
		{
			public object Context { get; set; } = default!;
		}
	}
}
