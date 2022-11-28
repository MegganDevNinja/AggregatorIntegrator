using System.Collections.Generic;
namespace Common
{
	public class UploadSettings
	{
		public ApiClientSettings Api { get; set; }

		public List<MenuTypeToStore> MenuTypeToStoreMapping { get; set; }

		public Dictionary<string, string> PropertyBag { get; set; }

	}
}
