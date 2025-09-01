using System.Text.RegularExpressions;

namespace Utilities
{
	public static class TSConstants
	{
		internal static List<string> ExcludedSections = new List<string>
		{
			"Promotions",
			"Desserts",
			"Hot Beverages",
			"Default",
			"Coupons"
		};

		internal static List<string> IncludedSections = new List<string>
		{
			"Offers"
		};

		internal static List<string> KioskExcludedSections = new List<string>
		{
			"Promotions",
			"Default"
		};

		internal static Dictionary<int, string> DisplayOrder = new Dictionary<int, string>
		{
			{ 2, "Whoppers" },
			{ 6, "King Jr.® Meals" },
			{ 8, "Sides & Dips" },
			{ 7, "Desserts" },
			{ 3, "Beef Burgers" },
			{ 4, "Chicken Burgers" },
			{ 0 ,"Coupons" },
			{ 1, "Favourites" },
			{ 5, "Family Meals" },
			{ 9, "King Value Meals" },
			{ 10, "Beverages"}

		};

		internal static Dictionary<int, string> MrDDisplayOrder = new Dictionary<int, string>
		{
			{ 3, "Whoppers" },
			{ 6, "King Jr.® Meals" },
			{ 7, "Sides & Dips" },
			{ 4, "Beef Burgers" },
			{ 5, "Chicken Burgers" },
			{ 2, "Family Meals" },
			{ 8, "Beverages"},
			{ 9, "Shakes"}

		};

		internal static List<string> SideGroups = new List<string>
		{
			"Crispy Chicken Wings",
			"Chicken Wings",
			"Nuggets",
			"Chicken Tenders",
			"Onion Rings",
			"Chilli Cheese Bites",
			"Crispy Dunked Wings",
			"Dunked Wings",
			"Nacho Cheese Loaded Fries",
			"Bacon Loaded Fries",
			"Fries"
		};

		internal static List<string> OutlierGroups = new List<string>
		{
			"Nacho Cheese Loaded Fries",
			"Bacon Loaded Fries",
			"Fries"
		};

		internal static List<string> SideDipGroups = new()
		{
			"Crispy Chicken Wings",
			"Chicken Wings",
			"Nuggets",
			"Chicken Tenders",
			"Onion Rings",
			"Chilli Cheese Bites"
		};

		internal static List<string> ExcludedEspressoBeverages = new List<string>
		{
			"Single Espresso",
			"Double Espresso",
			"Macchiato",
			"Cortado",
			"Hot Chocolate"
		};

		internal static List<string> ExcludedTwoForDealGroups = new List<string>
		{
			"Would you like to add another sauce",
			"Choose your favourite sauce",
			"Have it your way",
			"What would you like to remove"
		};

		internal static string Medium = "Medium";
		internal static string Large = "Large";
		public const string Lrg = "Lrg";
		public const string Med = "Med";
		internal static string JrSmall = "Jr Small";
		internal static string Small = "Small";
		internal static string DrinksMedium = "Drinks Medium";
		internal static string DrinksLarge = "Drinks Large";
		internal static string Fries = "Fries";
		internal static string MozzarellaSticks = "Mozzarella Cheese Sticks 4pc";
		public const string MedFries = "Med Fries";
		public const string MediumFries = "Medium Fries";
		public const string SmallFries = "Small Fries";
		public const string Sides = "Sides";
		public const string FriesSmall = "Fries Small";
		public const string Toy = "Toy";
		public const string Drinks = "Drinks";
		public const string DrinksSmall = "Drinks Small";
		public const string KingDrink = "King 2L Drink";
		public const string Only = "Only";
		public const string Promo = "Promo";
		internal static string LargeMealTitle = "Go Large";
		internal static string LargeMealSubtitle = "Large Side & Drink";
		internal static string MediumMealSubtitle = "Medium Side & Drink";
		internal static string Coupon = "Coupon";
		public const string LargeMeal = "Large Meal";
		public const string MediumMeal = "Medium Meal";
		public const string Nuggets = "Nuggets";
		public const string Shakes = "shake";
		public const string Bacon = "Bacon";
		public const string Halaal = "Halaal";
		public const string Classic = "Classic";
		public const string CheeseBurger = "Cheeseburger";
		public const string KingSize = "King Size";
		public const string TwoForDeals = "2";
		public const string SixPiece = "6 Piece";
		public const string Default = "Default";
		public const string UberEatsRevenueCentre = "401";
		public const string MrDRevenueCentre = "301";
		public const string KioskRevenueCentre = "701";
		public const string TagSplit = "-";
		public const string KingValue = "Value";
		public const string LoadedFries = "Loaded Fries";
		public const string VeganRoyale = "Vegan Royale";
		public const string LevelOneTag = "01-";
		public const string Meal = "Meal";
		public const string HotBeverages = "Hot Beverages";
		public const string Milkshake = "Milkshake";
		public const string Multiplier = "Multiplier";
		public const string SidesKingJr = "Sides King Jr";
		public const string ColdBeverages = "Cold Beverages";
		public const string StandaloneMeal = "Standalone";
		public const string KingJrMeals = "King Jr.® Meals";
		public const string GroupedMeals = "Grouped Meals";
		public const string Outlier = "Outlier";
		public const string DipsAndSauces = "Dips & Sauces";
		public const string MegaKingBox = "Mega King Box";
		public const string FullMenuType = "Full";
		public const string TwentyFourHourMenu = "24Hour";
		public const string Limited = "Limited";
		public const string NoShakes = "NoShakes";
		public const string PET = "PET";

		internal static Regex BeverageExclusions = new Regex(@"\b(small|medium|large|peach|lemon|berry blaze|apple|tall|short|single|double)\b\s*", RegexOptions.IgnoreCase);


		internal static Regex KioskBeverageExclusions = new Regex(@"\b(small|medium|large|tall|short|single|double)\b\s*", RegexOptions.IgnoreCase);

		internal static Regex DessertExclusions = new Regex(@"\b(small|medium|large)\b\s*", RegexOptions.IgnoreCase);
	}


}
