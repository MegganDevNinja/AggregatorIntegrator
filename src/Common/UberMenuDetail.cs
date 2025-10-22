using System.Collections.Generic;

namespace Common
{
	public class UberMenuDetail
	{
		public string MenuType { get; set; } = string.Empty;
		public string StoreId { get; set; } = string.Empty;
		public string MenuTypeId { get; set; } = string.Empty;
		public List<string> Exclusions { get; set; } = new();
	}
}
