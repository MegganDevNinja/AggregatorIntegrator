using System.Collections.Generic;

namespace Common
{
	public class MenuGenerationSettings
	{
		public Dictionary<string, string> AlaCartePromo { get; set; } = new();
		public Dictionary<string, string> LargePromo { get; set; } = new();
		public List<string> MediumSides { get; set; } = new();
		public List<string> LargeSides { get; set; } = new();

		// Initialize SectionMappings to an empty list to ensure it is not null
		public List<Section> SectionMappings { get; set; } = new();

		public class Section
		{
			public string Title { get; set; } = string.Empty;
			public List<string> Items { get; set; } = new();
		}

		public UploadSettings MrD { get; set; } = new();
		public UberUploadSettings UberEats { get; set; } = new();
	}
}
