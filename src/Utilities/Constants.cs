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
		public const string HotBeverages = "Hot Beverages";
		public const string BaristaHotBeverages = "Barista Hot Beverages";
		public const string SanRemo = "SR";
		public const string Medium = "Medium";
		public const string Large = "Large";
		public const string SandwichOnly = "Sandwich Only";
		public const string NinePieceSide = "Onion Rings";
		public const string NinePiece = "9 Piece";
		public const string SixPieceMedium = "6 Piece Meal Medium";
		public const string NinePieceMedium = "9 Piece Meal Medium";
		public const string UpcomingPromos = "Upcoming Promos";
		public const string BuildNo = "Build No";
		public const string SixPiece = "6 Piece";
		public const string Condiment = "condiment";
		public const string NinePieceTS = "9 Pc";
		public const string SixPieceTS = "6 Pc";
		public const string MainItemCondimentsIdentifier = "/001";
		public const string SideItemCondimentsIdentifier = "/002";
		public const string OptionsUniqueIdentifier = "/*";
		public const string BeverageCategorySeperator = "--";
		public const string MainItemIdentifier = "--M";

		public const string HotBeverage = "Hot Beverages";
		public const string ColdBeverage = "Cold Beverages";
		public const string ShakeBeverage = "Shakes";
		public const string EspressoBeverage = "Espresso Beverages";
		public const string Sides = "Sides";
		public const string FamilyFeast = "Family Feast";
		public const string Beverages = "Drink";

		public static List<string> MainItems { get; set; } = new List<string>()
		{
			"burger",
			"whopper® jr",
			"1 piece king's chicken",
			"2 piece king's chicken",
			"3 piece king's chicken",
			"mozzarella sticks 4 piece",
			"onion rings 6 piece",
			"onion rings 9 piece",
			"chilli cheese bites 4 piece",
			"chilli cheese bites 6 piece",
			"nacho cheese loaded fries",
			"bacon loaded fries",
			"dunked chicken wings"
		};

		public static List<string> Exclusions { get; set; } = new List<string>
		{
			"Medium",
			"Large",
			"Onion Rings",
			"Chilli Cheese Bites",
			"Chicken Wings",
			"Crispy Chicken Wings",
		};

		public static List<string> HotBeveragesAndDessert { get; set; } = new List<string>
		{
			"Hot Beverages",
			"Desserts"
		};

		public static List<string> OnlineAggregatorExclusions { get; set; } = new List<string>
		{
			"Whopper® King Box",
			"Big King King Box",
			"Extra Long Chilli Cheeseburger King Box",
			"Big King Chicken King Box",
			"Original Chicken Chilli Cheese King Box"
		};
		public static List<string> SixPieceSides { get; set; } = new()
		{
			"Chicken Wings",
			"Chilli Cheese Bites",
			"Dunked Wings"
		};


		public static List<string> JrPromoInclusions { get; set; } = new List<string>
		{
			"Dip",
			"Pepsi Max"
		};

		public static List<string> SideDipGroups = new()
		{
			"Crispy Chicken Wings",
			"Chicken Wings",
			"Nuggets",
			"Chicken Tenders",
			"Onion Rings",
			"Chilli Cheese Bites"
		};
	}
}
