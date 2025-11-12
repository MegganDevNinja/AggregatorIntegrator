using System.ComponentModel;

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
			Classic = 73,
			Halaal = 74
		}

		public enum MenuSections
		{
			[Description("Family Meals")]
			FamilyMeals,
			[Description("KingBox Whopper")]
			KingsChicken,
			[Description("Whoppers")]
			Whoppers,
			[Description("Whopper Jr. Cheese")]
			WhopperJrCheese,
			[Description("Beef Burgers")]
			BeefBurgers,
			[Description("Chicken Burgers")]
			ChickenBurgers,
			[Description("King Jr.® Meals")]
			KidsJuniorMeals,
			[Description("Shakes")]
			Shakes,
			[Description("Sides & Dips")]
			SidesAndDips,
			[Description("Cold Beverages")]
			ColdBeverages,
			[Description("Upcoming Promos")]
			UpcomingPromos,
			[Description("Hot Beverages")]
			HotBeverages,
			[Description("Espresso Beverages")]
			EspressoBeverages,
			[Description("Desserts")]
			Desserts,
			[Description("Default")]
			Default,
			[Description("Coupons")]
			Coupons,
			[Description("Favourites")]
			Favourites,
			[Description("Beverages")]
			Beverages,
			[Description("King Value Meals")]
			KingValueMeals,
			[Description("New on the Menu")]
			NewOnTheMenu,
			[Description("Breakfast")]
			Breakfast,
			[Description("Limited")]
			Limited

		}

		public enum KioskMenuSections
		{
			[Description("Family Meals")]
			FamilyMeals,
			[Description("KingBox Whopper")]
			KingsChicken,
			[Description("Whoppers")]
			Whoppers,
			[Description("Whopper Jr. Cheese")]
			WhopperJrCheese,
			[Description("Beef Burgers")]
			BeefBurgers,
			[Description("Beverages")]
			Beverages,
			[Description("Chicken Burgers")]
			ChickenBurgers,
			[Description("King Jr.® Meals")]
			KidsJuniorMeals,
			[Description("Sides & Dips")]
			SidesAndDips,
			[Description("Upcoming Promos")]
			UpcomingPromos,
			[Description("Desserts")]
			Desserts,
			[Description("Default")]
			Default,
			[Description("Coupons")]
			Coupons,
			[Description("Favourites")]
			Favourites,
			[Description("King Value Meals")]
			KingValueMeals,
			[Description("Breakfast")]
			Breakfast,
			[Description("New on the Menu")]
			NewOnTheMenu
		}
	}

}


