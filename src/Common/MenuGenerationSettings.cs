using System.Collections.Generic;

namespace Common
{
	public class MenuGenerationSettings
	{
		public string BaseImageUrl { get; set; }

		public string DessertJr { get; set; }

		public string NoSoftServe { get; set; }

		public Dictionary<string, string> ImageSynonyms { get; set; }

		public Dictionary<string, string> Replacements { get; set; }

		public List<Section> SectionMappings { get; set; }

		public class Section
		{
			public string Title { get; set; }
			public List<string> Items { get; set; }
		}

		public UploadSettings MrD { get; set; }
		public UploadSettings UberEats { get; set; }

	}

}
