using Newtonsoft.Json;

namespace PoS.OHEICS
{
    public abstract class ResponseBase<T>
    {
        [JsonProperty("D")]
        public ResponseBody Body { get; set; } = default!;

		public class ResponseBody
        {
            public bool IsSuccess { get; set; }
            public string ErrorMessage { get; set; } = default!;
			public string PoSResponse { get; set; } = default!;
			public virtual T Data { get; set; } = default!;
			public string OrderConfirmationNumber { get; set; } = string.Empty;
		}
    }
}
