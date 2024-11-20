using System.Collections.Generic;
namespace Common
{
	public class UploadSettings
	{
		public ApiClientSettings Api { get; set; }

		public List<MenuDetail> MenuDetail { get; set; } = new List<MenuDetail>();
		public List<TSMenuDetail> TSMenuDetail { get; set; } = new List<TSMenuDetail>();
		public List<string> FeaturedItems { get; set; } = new();

		public Dictionary<string, string> PropertyBag { get; set; } = new Dictionary<string, string>();

	}
}
