namespace PoS.OHEICS.Payment
{
    internal class GetPaymentOptionsRequest
	{
        public Session session { get; set; } = default!;
		public Request request { get; set; } = default!;

		public class Request
        {
			public object Context { get; set; } = default!;
		
		}

    }
}
