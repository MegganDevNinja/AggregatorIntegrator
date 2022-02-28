using Newtonsoft.Json;

namespace PoS.OHEICS
{
    internal class OHEICSError
    {
        [JsonProperty("D")]
        public ResponseBody Body { get; set; } = default!;
	}

    public class ResponseBody
    {
        public string __type { get; set; } = default!;
		public object Context { get; set; } = default!;
		public string ErrorMessage { get; set; } = default!;
		public int ErrorType { get; set; }
        public bool IsOrderClosedinPos { get; set; }
        public bool IsSuccess { get; set; }
        public Validationerror[] ValidationErrors { get; set; } = default!;
		public object LastOrderStorePhoneNumber { get; set; } = default!;
		public object OrderConfirmationNumber { get; set; } = default!;
		public object OrderId { get; set; } = default!;
		public int OrderStatus { get; set; }
        public object POSResponse { get; set; } = default!;
		public object POSValue { get; set; } = default!;
		public object ProviderErrorMessage { get; set; } = default!;
	}

    public class Validationerror
    {
        public string __type { get; set; } = default!;
		public object ErrorCode { get; set; } = default!;
		public string ErrorDescription { get; set; } = default!;
	}
}
