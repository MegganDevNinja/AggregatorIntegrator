using System.Collections.Generic;
namespace Common
{
	public class UploadSettings
	{
		public ApiClientSettings Api { get; set; }

		public List<MenuDetail> MenuDetail { get; set; } = new List<MenuDetail>();
		public List<TSMenuDetail> TSMenuDetail { get; set; } = new List<TSMenuDetail>();
		public List<string> FeaturedItems { get; set; } = new();
		public string RecurrenceRule { get; set; }
		public int StartHour { get; set; }
		public int StartMinute { get; set; }
		public int EndHour { get; set; }
		public int EndMinute { get; set; }
		public Dictionary<string, string> PropertyBag { get; set; } = new Dictionary<string, string>();
	}
}
