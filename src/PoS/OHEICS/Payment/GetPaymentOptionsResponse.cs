
using Newtonsoft.Json;

namespace PoS.OHEICS.Payment
{
	internal class GetPaymentOptionsResponse : ResponseBase<PaymentMethodsAvailable>
	{
		private ResponseBody _body = default!;

		[JsonProperty("D")]
		public ResponseBody PaymentOptionsBody
		{
			get { return _body; }
			set
			{
				_body = value;
				this.Body = new ResponseBase<PaymentMethodsAvailable>.ResponseBody
				{
					Data = value.PaymentMethodsAvailable[0],
					ErrorMessage = value.ErrorMessage,
					IsSuccess = value.IsSuccess
				};
			}
		}

		public new class ResponseBody
		{
			public string __type { get; set; } = default!;
			public bool IsSuccess { get; set; }
			public string ErrorMessage { get; set; } = default!;
			public PaymentMethodsAvailable[] PaymentMethodsAvailable { get; set; } = default!;
		}
	}

		public class PaymentMethodsAvailable
		{
			public int ChannelPaymentMethodId { get; set; }
		}
	}
