using System.Collections.Generic;

namespace Common
{
	public class MenuGenerationSettings
	{
		public Dictionary<string, string> AlaCartePromo { get; set; } = new();
		public Dictionary<string, string> LargePromo { get; set; } = new();
		public List<string> MediumSides { get; set; } = new();
		public List<string> LargeSides { get; set; } = new();
		public List<Section> SectionMappings { get; set; }
		public List<string> MiscItems { get; set; } = new();

		public class Section
		{
			public string Title { get; set; }
			public List<string> Items { get; set; }
		}

		public UploadSettings MrD { get; set; }
		public UberUploadSettings UberEats { get; set; }

	}
}
