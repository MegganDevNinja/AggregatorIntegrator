using System.Collections.Generic;

namespace Common
{
	public class UberMenuDetail
	{
		public string MenuType { get; set; }
		public string StoreId { get; set; }
		public string MenuTypeId { get; set; }
		public List<string> Exclusions { get; set; } = new();
	}
}
