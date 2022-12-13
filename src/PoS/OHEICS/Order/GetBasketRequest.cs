namespace PoS.OHEICS.Order
{
	internal class GetBasketRequest
	{
		public Session session { get; set; } = default!;
		public RequestBody request { get; set; } = default!;

		public class RequestBody
		{
			public object Context { get; set; } = default!;
			public bool IsDiscountProcessingRequired { get; set; }
			public object PaymentDetails { get; set; } = default!;
		}
	}
}
