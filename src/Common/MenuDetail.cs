using System.Collections.Generic;

namespace Common
{
	public class MenuDetail
	{
		public string StoreId { get; set; } = string.Empty;
		public string MenuType { get; set; } = string.Empty;
		public List<string> Exclusions { get; set; } = new List<string>();
	}
}
