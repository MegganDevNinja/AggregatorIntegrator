using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using Common;
using Newtonsoft.Json;
using PoS.TransactionServices.Menus;

namespace PoS.TransactionServices.DTO
{
	public class TSMenu
	{
		public List<Section> Sections { get; set; } = new();
		public List<ComboMeals> ComboMeals { get; set; } = new();
		public List<TSComboMeals> TSComboMeals { get; set; } = new();
		public List<Meal> Meals { get; set; } = new();
		public List<Drinks> Beverages { get; set; } = new();
		public List<Dessert> Desserts { get; set; } = new();
		public List<Meal> OutlierProducts { get; set; } = new();
		public List<Section> OrderedSections => Sections.OrderBy(section => section?.Title?.Split("-")[1]).ToList();
		public Dictionary<int, string> SectionOrderIndex =>
			OrderedSections.ToDictionary(
				sectionOrderNumber => MenuCategoryOrderNumber++,
				section => section.StrippedTitle);

		private int MenuCategoryOrderNumber = 0;

	}

	public class TSComboMeals
	{
		public int ComboMealId { get; set; } = default!;
		public string Name { get; set; } = default!;
		public string GroupName { get; set; } = default!;
		public string Description { get; set; } = default!;
		public string ImageUrl { get; set; } = default!;
		public List<CondimentGroupRule> CondimentGroups = new();
		public List<string> Tags { get; set; } = new();
		public List<ComboMeals> ComboMealItems { get; set; } = new();
		public List<ComboGroups> ComboGroups { get; set; } = new();
		public List<Prices> ComboPrices { get; set; } = new();
		public List<TSComboMeals> GroupedComboMeals { get; set; } = new();
		public bool IsStandaloneMeal => ComboGroups.Count >= 4 && !Tags.Any(tag => tag.Contains("Sides & Dips"))
			|| Tags.Any(tag => tag.Contains("King Value")
			|| Tags.Any(tag => tag.Contains("Coupons")));
		public bool IsPromoMeal { get; set; } = false;
		public string PromoType { get; set; } = default!;
		public bool IsOutlierItem => ComboGroups.Any(group => !group.ComboMealItems.Any());
		public bool IsGroupedMeal => Tags.Any(tag => SideDipGroups.Any(tag.Contains));
		public bool IsKingSizeCmb => Tags.Any(tag => tag.Contains("Family Meals"));
		public bool IsDipsAndSauces => Tags.Any(tag => tag.Contains("Dips & Sauces"));
		public bool IsShake => Tags.Any(tag => tag.Contains("Shakes"));
		public bool IsStandardCombo => !IsStandaloneMeal && !IsOutlierItem && !IsGroupedMeal;
		public bool IsTwoForDeal => TwoForDealCombos.Any(ComboMealId.Equals);
		public bool IsBeverage => Tags.Any(tag => tag.Contains("Beverages"));
		public bool IsDessert => Tags.Any(tag => tag.Contains("Desserts"));
		public bool IsMegaKingBox => ComboMealId == 1007165;
		public bool IsCoupon => Tags.Any(tag => tag.Contains("Coupons"));
		public bool IsBreakfast => Tags.Any(tag => tag.Contains("Breakfast"));
		public bool IsLimitedMenuItem => Tags.Any(tag => tag.Contains("Limited"));
		public int FamilyGroupRef { get; set; }


		public List<int> TwoForDealCombos = new()
		{
			1007133,
			1007136,
			1007129,
			1007130,
			1007134,
			1007135,
			1007153,
			1007154,
			1007156,
			1007157,
			1007150,
			1007151,
			1007152,
			1007155,
			1007158,
			1007159,
			1007160,
			1007161,
			1007162,
			1007163,
			1007164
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

	public class Section
	{
		public string Title { get; set; } = default!;
		public IEnumerable<string> ItemNames { get; set; }
		public int MenuItemId { get; set; }
		public List<SectionItems> SectionItems { get; set; } = new();
		public string StrippedTitle => Regex.Replace(Title, @"[\d-]+", "").Trim();
		public bool IsBreakfast => StrippedTitle == "Breakfast";
		public bool IsLimitedMenu => StrippedTitle == "Limited";
		public List<TSComboMeals> ComboMeals { get; set; } = new();
		public string GroupName { get; set; }
		public int OrderIndex { get; set; }
	}

	public class SectionItems
	{
		public string ItemName { get; set; } = default!;
		public string MenuItemId { get; set; } = default!;
		public List<string> Tags { get; set; } = new();
		public TSComboMeals ComboMeals { get; set; } = new();
	}

	public class ComboMeals : MealItem
	{
		public string Name { get; set; } = default!;
		public string MealType { get; set; } = default!;
		public string SectionTitle { get; set; } = default!;
		public IEnumerable<ComboGroups> ComboGroups { get; set; }
		public Meal ALaCarte { get; set; } = new();
		public Meal MediumMeal { get; set; }
		public Meal LargeMeal { get; set; }
		public List<ComboGroups> FamilyCombos { get; set; } = new();
		public List<ComboGroups> KidsJuniorMeals { get; set; } = new();
		public List<ComboGroups> KingBoxMeals { get; set; } = new();
		public List<Drinks> Beverages { get; set; } = new();
		public List<ComboGroups> CouponMeals { get; set; } = new();
		public List<ComboGroups> KingValueMeals { get; set; } = new();

		public bool IsTwoForDeal => Name.Contains("2")
			|| Name.Contains("Crispy Chicken Deal")
			|| Name.Contains("Crispy Chicken Cheese Deal")
			|| Name.Contains("BK® Crunch Deal")
			|| Name.Contains("BK® Crunch Cheese Deal");

		public List<ComboGroups> UnconventionalMeals { get; set; } = new();
	}

	public class ComboGroups : MealItem
	{
		public string Name { get; set; } = default!;
		public string MenuItemId { get; set; } = default!;
		public string ComboMealId { get; set; } = default!;
		public int Count { get; set; }
		public string Description { get; set; } = default!;
		public bool IsDefault { get; set; }
		public string ImageUrl { get; set; } = default!;
		public bool IsMainGroup { get; set; }
		public List<ComboMealItems> ComboMealItems { get; set; } = new();
		public bool UnconventionalCouponGroup => Name == "Sml Hot Chocolate";
		public Prices Prices { get; set; } = new();
		public CondimentsGroups CondimentGroups { get; set; } = new();

		public List<Variants> MealVariants { get; set; } = new();
		public bool IsMainItem => Name.ToLower().Contains("burger")
			|| Name.ToLower().Contains("nuggets")
			|| Name.ToLower().Contains("whopper")
			|| Name.ToLower().Contains("big king")
			|| Name.ToLower().Contains("king peri crispy chicken")
			|| Name.ToLower().Contains("king peri original chicken")
			|| Name.ToLower().Contains("original chicken chilli cheese");


		public bool IsKingBoxMainItem => Name.ToLower().Contains("king peri")
			|| Name.ToLower().Contains("value")
			|| Name.ToLower().Contains("whopper")
			|| Name.ToLower().Contains("big king")
			|| Name.ToLower().Contains("original chicken chilli cheese")
			|| Name.ToLower().Contains("extra long chilli cheeseburger")
			|| Name.ToLower().Contains("sasuke")
			|| Name.ToLower().Contains("naruto");

		public bool IsAllDrinks => ComboMealItems.Count() >= 44;

		public bool IsTwoForDeal => Name.Contains("2")
			|| Name.Contains("Crispy Chicken Deal")
			|| Name.Contains("Crispy Chicken Cheese Deal")
			|| Name.Contains("BK® Crunch Deal")
			|| Name.Contains("BK® Crunch Cheese Deal");

		public bool IsTshirt => Name.Contains("T-Shirt");
		public bool IsMegaKingBox => ComboMealId == "1007165";
	}

	public class Variants
	{
		public Meal ALaCarte { get; set; } = new();
		public Meal MediumMeal { get; set; } = new();
		public Meal LargeMeal { get; set; } = new();
	}

	public class ComboMealItems
	{
		public string MenuRefId { get; set; } = default!;
		public List<string> Tags { get; set; } = new();
		public string MenuItemName { get; set; } = default!;
		public string Description { get; set; } = default!;
		public int Count { get; set; }
		public bool IsDefault { get; set; }
		public string ImageUrl { get; set; } = default!;
		public bool IsSecondaryDefault => Tags?.Any(x => x == "Default 02" || x == "Default 03") ?? false;
		public bool IsMediumDefault => Tags?.Any(x => x == "Default 02" || x == "Default 01") ?? false;
		public bool IsLargeDefault => Tags?.Any(x => x == "Default 03") ?? false;
		public IEnumerable<Prices> ComboPrices { get; set; }
		public IEnumerable<Prices> AlaCarteItemPrices { get; set; }
		public List<Prices> Prices { get; set; } = new();
		public CondimentsGroups CondimentsGroups { get; set; } = new();
		public bool IsDefaultKingSizeComboItems => MenuItemName.ToLower().Contains("whopper")
			|| MenuItemName.ToLower().Contains("nuggets")
			|| MenuItemName.ToLower() == "cheeseburger"
			|| MenuItemName.ToLower() == "big king®"
			|| MenuItemName.ToLower().Contains("chicken")
			|| MenuItemName.ToLower().Contains("Pepsi Max 2 Litre");

		public bool IsTwoForDeal => MenuItemName.Contains("2")
			|| MenuItemName.Contains("Crispy Chicken Deal")
			|| MenuItemName.Contains("Crispy Chicken Cheese Deal")
			|| MenuItemName.Contains("BK® Crunch Deal")
			|| MenuItemName.Contains("BK® Crunch Cheese Deal");
		public bool IsMainItem { get; set; }

	}

	public class Prices
	{
		public int PricingTier { get; set; }
		public decimal Price { get; set; }
		public decimal FormattedPrice => decimal.Parse(Price.ToString("F2"));
		public decimal PriceInRands => Price / 100m;

		public double PriceInRandsAndCents => (double)Price * 100;
	}

	public class Meal : MealItem
	{
		public string GroupName { get; set; } = default!;
		public string Name { get; set; } = default!;
		public string Id { get; set; } = default!;
		public ALaCarte ALaCarte { get; set; }

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public List<Sides> Sides { get; set; }

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public List<Drinks> Drinks { get; set; }

		public bool IsPromo { get; set; }
		public bool IsPromoPricing { get; set; }
		public bool IsLargeMealPromoPricing { get; set; }


	}

	public class ALaCarte
	{
		public string Name { get; set; } = default!;
		public string Description { get; set; } = default!;
		public string MenuItemId { get; set; } = default!;
		public string ImageUrl { get; set; } = default!;
		public CondimentsGroups CondimentGroups { get; set; }
		public List<Prices> Prices { get; set; }
		public List<string> Tags { get; set; } = default!;
		public bool IsBreakfast => Tags is not null && Tags.Any(tag => tag.Contains("Breakfast"));
	}

	public class Sides
	{
		public string Id { get; set; }
		public string GroupName { get; set; } = default!;
		public string Name { get; set; } = default!;
		public string MenuItemId { get; set; } = default!;
		public bool IsDefault { get; set; }
		public string ImageUrl { get; set; } = default!;
		public CondimentsGroups CondimentGroups { get; set; }
		public List<Prices> Prices { get; set; }
	}

	public class Drinks : MealItem
	{
		public string Id { get; set; }
		public string GroupName { get; set; } = default!;
		public string Name { get; set; } = default!;
		public string Description { get; set; } = default!;
		public string ImageUrl { get; set; } = default!;
		public string MenuItemId { get; set; } = default!;
		public List<Prices> Prices { get; set; }
		public List<Drinks> DrinksGroups { get; set; } = new();
		public bool IsDefault { get; set; } = default!;
		public string DrinkType { get; set; } = default!;
		public List<string> DrinkTags { get; set; } = new();
		public bool IsPromo { get; set; } = false;
		public bool IsPromoPricing { get; set; } = false;
	}

	public abstract class MealItem
	{
		public string Name { get; set; }
		public ComboMeals ComboMeals { get; set; }
		public Drinks Drinks { get; set; }
	}

	public class Dessert : MealItem
	{
		public string Id { get; set; }
		public string GroupName { get; set; } = default!;
		public string Name { get; set; } = default!;
		public string Description { get; set; } = default!;
		public string ImageUrl { get; set; } = default!;
		public string MenuItemId { get; set; } = default!;
		public CondimentsGroups CondimentsGroups { get; set; }
		public List<Prices> Prices { get; set; }
		public bool IsDefault { get; set; } = default!;
		public List<string> Tags { get; set; } = new();
	}

	public class DrinkGroups
	{

	}

	public class CondimentsGroups
	{
		public string Name { get; set; }
		public IEnumerable<Condiments> Condiments { get; set; } = Enumerable.Empty<Condiments>();
	}

	public class Condiments
	{
		public string Name { get; set; } = default!;
		public string ImageUrl { get; set; } = default!;
		public int? CondimentGroupRefId { get; set; }
		public string CondimentGroupRefName { get; set; }
		public int MaximumCount { get; set; }
		public int MinimumCount { get; set; }
		public IEnumerable<CondimentRefItems> CondimentRefItems { get; set; }
		public bool IsPromoCondiment => Name.Contains("What would you like to remove", StringComparison.OrdinalIgnoreCase);



	}
	public class CondimentRefItems
	{
		public string Name { get; set; } = default!;
		public string CondimentId { get; set; } = default!;
		public IEnumerable<Prices> Prices { get; set; }
		public string ImageUrl { get; set; } = default!;
		public List<string> Tags { get; set; } = default!;
	}

}
