using System.ComponentModel;
using System.Runtime.Serialization;

namespace Utilities
{
	public class Enums
	{
		public enum MenuType
		{
			Halaal,
			Classic,
			HalaalTest,
			ClassicTest
		}

		public enum MenuTypeId
		{
			[Description("Classic")]
			Classic = 73,
			[Description("Halaal")]
			Halaal = 74
		}
	}
}
