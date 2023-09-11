using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace PoS.OHEICS.Order
{
	public class GetMenuIdResponse : ResponseBase<string>
	{
		private ResponseBody _body = default!;

		[JsonProperty("D")]
		public ResponseBody MenuIdResponseBody
		{
			get { return _body; }
			set
			{
				_body = value;
				this.Body = new ResponseBase<string>.ResponseBody
				{
					Data = value.MenuId,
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
			public string MenuId { get; set; } = default!;
		}
	}
}
