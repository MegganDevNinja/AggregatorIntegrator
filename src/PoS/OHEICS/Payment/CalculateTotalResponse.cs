using Newtonsoft.Json;

namespace PoS.OHEICS.Payment
{
    internal class CalculateTotalResponse
    {
        [JsonProperty("D")]
        public ResponseBody Body { get; set; } = default!;

		public class ResponseBody
        {
            public bool IsSuccess { get; set; }
            public string ErrorMessage { get; set; } = default!;
			public float TotalAmountOfDiscount { get; set; }
            public float TotalAmountOfSurcharge { get; set; }
            public float TotalAmountOfTax { get; set; }
            public float TotalPrice { get; set; }
            public float TotalPriceOriginal { get; set; }
			public string POSResponse { get; set; } = default!;
		}
    }
    public class Total
    {
        public decimal Price { get; set; }
    }
}
