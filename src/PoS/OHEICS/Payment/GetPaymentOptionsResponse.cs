
namespace PoS.OHEICS.Payment
{
	internal class GetPaymentOptionsResponse : ResponseBase<PaymentOptions>
	{
	}
	public class PaymentOptions
	{
		public string __type { get; set; } = default!;
		public bool IsSuccess { get; set; }

	}
}
