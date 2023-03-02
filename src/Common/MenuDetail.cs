using System.Collections.Generic;

namespace Common
{
	public class MenuDetail
	{
		public string StoreId { get; set; }
		public string MenuType { get; set; }
		public List<string> Exlusions { get; set; } = new List<string>();
		public List<string> GroupedItems { get; set; } = new List<string>();
		public List<string> MealsNoVariants { get; set; } = new List<string>();
		public List<string> SidesPriceException { get; set; } = new List<string>();
	}
}
