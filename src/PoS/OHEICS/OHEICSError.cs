using Newtonsoft.Json;

namespace PoS.OHEICS
{
    internal class OHEICSError
    {
        [JsonProperty("D")]
        public ResponseBody Body { get; set; }
    }

    public class ResponseBody
    {
        public string __type { get; set; }
        public object Context { get; set; }
        public string ErrorMessage { get; set; }
        public int ErrorType { get; set; }
        public bool IsOrderClosedinPos { get; set; }
        public bool IsSuccess { get; set; }
        public Validationerror[] ValidationErrors { get; set; }
        public object LastOrderStorePhoneNumber { get; set; }
        public object OrderConfirmationNumber { get; set; }
        public object OrderId { get; set; }
        public int OrderStatus { get; set; }
        public object POSResponse { get; set; }
        public object POSValue { get; set; }
        public object ProviderErrorMessage { get; set; }
    }

    public class Validationerror
    {
        public string __type { get; set; }
        public object ErrorCode { get; set; }
        public string ErrorDescription { get; set; }
    }
}
