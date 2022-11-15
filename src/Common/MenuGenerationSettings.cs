using System.Collections.Generic;

namespace Common
{
	public class MenuGenerationSettings
	{
		public Dictionary<string, string> ImageSynonyms { get; set; }

		public List<Section> SectionMappings { get; set; }

		public class Section
		{
			public string Title { get; set; }
			public List<string> Items { get; set; }
		}

		public UploadSettings UploadSettings { get; set; }
	}

}
