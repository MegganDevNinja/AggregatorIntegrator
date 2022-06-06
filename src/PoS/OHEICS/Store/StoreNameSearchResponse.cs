using Newtonsoft.Json;

namespace PoS.OHEICS.Store
{
	internal class StoreNameSearchResponse : ResponseBase<Storelist[]>
	{
		private ResponseBody storeBody = default!;

		[JsonProperty("D")]
		public ResponseBody StoreResponse
		{
			get { return storeBody; }
			set
			{
				storeBody = value;
				this.Body = new ResponseBase<Storelist[]>.ResponseBody
				{
					Data = value.Stores,
					ErrorMessage = value.ErrorMessage,
					IsSuccess = value.IsSuccess
				};
			}
		}
		public new class ResponseBody
		{
			public bool IsSuccess { get; set; } = default!;
			public string ErrorMessage { get; set; } = default!;
			public Storelist[] Stores { get; set; } = default!;
		}
	}
}

