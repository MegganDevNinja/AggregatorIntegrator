using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utilities
{
	public class Constants
	{
		public const string PlantBasedBurger = "Plant Based";
		public const int DisplayOrderKingSizeComboNuggets = 4;
		public const string BeveragesCategory = "Beverages";
		public const string Drinks = "Drinks";
		public static List<string> MainItems { get; set; } = new List<string>()
		{
			"burger",
			"whopper® jr",
			"king's chicken and fries"
		};

		public static List<string> Exclusions { get; set; } = new List<string>
		{
			"Medium",
			"Large",
			"Onion Rings",
			"Chilli Cheese Bites",
			"Chicken Wings",
			"Crispy Chicken Wings"
		};
	}
}
