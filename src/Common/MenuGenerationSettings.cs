using System.Collections.Generic;

namespace Common
{
	public class MenuGenerationSettings
	{
		public string BaseImageUrl { get; set; }
		public string KioskBaseImageUrl { get; set; }
		public string Exclusion { get; set; }

		public Dictionary<string, string> ImageSynonyms { get; set; }

		public Dictionary<string, string> Replacements { get; set; }
		public Dictionary<string, string> AlaCartePromo { get; set; } = new();
		public Dictionary<string, string> LargePromo { get; set; } = new();
		public List<string> MediumSides { get; set; }
		public List<string> LargeSides { get; set; }

		public List<string> Coupons { get; set; }
		public List<string> KingJrDefaultItems { get; set;}
		public List<string> KingSizeComboDefaultItems { get; set; }
		public List<string> UnconventionalMeals { get; set; }



		public List<Section> SectionMappings { get; set; }

		public class Section
		{
			public string Title { get; set; }
			public List<string> Items { get; set; }
		}

		public UploadSettings MrD { get; set; }
		public UberUploadSettings UberEats { get; set; }

	}
}
