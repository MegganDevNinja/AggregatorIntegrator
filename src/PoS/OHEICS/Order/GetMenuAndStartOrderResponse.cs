using Newtonsoft.Json;

namespace PoS.OHEICS.Order
{
    internal class GetMenuAndStartOrderResponse : ResponseBase<MenuRootCategory>
	{
		private ResponseBody menuBody = default!;

		[JsonProperty("D")]
		public ResponseBody MenuResponse
		{
			get { return menuBody; }
			set
			{
				menuBody = value;
				this.Body = new ResponseBase<MenuRootCategory>.ResponseBody
				{
					Data = value.MenuRootCategory,
					ErrorMessage = value.ErrorMessage,
					IsSuccess = value.IsSuccess
				};
			}
		}
		public new class ResponseBody
		{
			public bool IsSuccess { get; set; } = default!;
			public string ErrorMessage { get; set; } = default!;
			public MenuRootCategory MenuRootCategory { get; set; } = default!;
		}
	}

    public class Menu
	{

		public MenuRootCategory MenuRootCategory { get; set; }
	}
}
