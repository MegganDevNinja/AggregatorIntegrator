using System.Collections.Generic;
namespace Common
{
	public class UploadSettings
	{
		public string BaseImageUrl { get; set; }

		public ApiClientSettings Api { get; set; }

		public List<MenuTypeToStore> MenuTypeToStoreMapping { get; set; }

	}
}
