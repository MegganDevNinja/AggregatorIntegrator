using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PoS.TransactionServices.Menus;

namespace PoS.TransactionServices.DTO
{
	public class TSMenu
	{
		public List<Section> Sections { get; set; } = new();
		public List<ComboMeals> ComboMeals { get; set; } = new();
		public List<Meal> Meals { get; set; } = new();
		public List<Drinks> Beverages { get; set; } = new();
		public List<Dessert> Desserts { get; set; } = new();
		public List<Meal> OutlierProducts { get; set; } = new();
		public List<Section> OrderedSections => Sections.OrderBy(section => section.Title.Split("-")[1]).ToList();
		public Dictionary<int, string> SectionOrderIndex =>
			OrderedSections.ToDictionary(
				sectionOrderNumber => MenuCategoryOrderNumber++,
				section => section.StrippedTitle);
		
		private int MenuCategoryOrderNumber = 0;

	}

	public class Section
	{
		public string Title { get; set; } = default!;
		public IEnumerable<string> ItemNames { get; set; }
		public int MenuItemId { get; set; }
		public List<SectionItems> SectionItems { get; set; } = new();
		public string StrippedTitle => Regex.Replace(Title, @"[\d-]+", "").Trim();
	}

	public class SectionItems
	{
		public string ItemName { get; set; } = default!;
		public string MenuItemId { get; set; } = default!;
		public List<string> Tags { get; set; } = new();
		public bool NotTwoForDeal => MenuItemId == "1004060"
			|| MenuItemId == "1005004"
			|| MenuItemId == "1005022"
			|| MenuItemId == "1005040";

    }

	public class ComboMeals
	{
		public string Name { get; set; } = default!;

		public bool IsMegaKingBox => Name.Contains("Mega King Box");
		public bool IsBundleMeal => Name.Contains("Bundle", StringComparison.OrdinalIgnoreCase);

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
		public List<string> Tags { get; set; } = new();
	}

	public class ComboGroups
	{
		public string Name { get; set; } = default!;
		public string ComboMealId { get; set; } = default!;
		public int Count { get; set; }
		public string Description { get; set; } = default!;
		public bool IsDefault { get; set; }
		public string ImageUrl { get; set; } = default!;
		public bool IsMainGroup { get; set; }
		public IEnumerable<ComboMealItems> ComboMealItems { get; set; }
		public bool UnconventionalCouponGroup => Name == "Sml Hot Chocolate";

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

		public bool IsMegaKingBox => ComboMealId == "1007165";
		public bool IsBundleMeal => Name.Contains("Bundle", StringComparison.OrdinalIgnoreCase);
		public bool IsTwoForDeal =>
			ComboMealId == "1007129"
			|| ComboMealId == "1007130"
			|| ComboMealId == "1007133"
			|| ComboMealId == "1007134"
			|| ComboMealId == "1007135"
			|| ComboMealId == "1007136"
			|| ComboMealId == "1007150"
			|| ComboMealId == "1007151"
			|| ComboMealId == "1007152"
			|| ComboMealId == "1007153"
			|| ComboMealId == "1007154"
			|| ComboMealId == "1007155"
			|| ComboMealId == "1007156"
			|| ComboMealId == "1007157"
			|| ComboMealId == "1007158"
			|| ComboMealId == "1007159"
			|| ComboMealId == "1007160"
			|| ComboMealId == "1007161"
			|| ComboMealId == "1007162"
			|| ComboMealId == "1007163"
			|| ComboMealId == "1007164"
			|| ComboMealId == "1007164";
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
		public CondimentsGroups CondimentsGroups { get; set; } = new();
		public bool IsDefaultKingSizeComboItems => MenuItemName.ToLower().Contains("whopper")
			|| MenuItemName.ToLower().Contains("nuggets")
			|| MenuItemName.ToLower() == "cheeseburger"
			|| MenuItemName.ToLower() == "big king®"
			|| MenuItemName.ToLower() == "pepsi max 2 litre";

		public bool IsMainMegaKingBoxItem => MenuRefId == "1004701";
		public bool IsShake => MenuItemName.Contains("shake", StringComparison.OrdinalIgnoreCase);

		public bool IsMainItem { get; set; }

	}

	public class Prices
	{
		public int PricingTier { get; set; }
		public decimal Price { get; set; }
		public decimal FormattedPrice => decimal.Parse(Price.ToString("F2"));

		public double PriceInRandsAndCents => (double)Price * 100;
	}

	public class Meal
	{
		public string GroupName { get; set; } = default!;
		public string Name { get; set; } = default!;
		public string Id { get; set; } = default!;
		public ALaCarte ALaCarte { get; set; }
		public List<Sides> Sides { get; set; }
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
		public bool IsDiscountAddon => Tags is not null && Tags.Any(tag => tag.Contains("Discount"));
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

	public class Drinks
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
		public bool IsDiscountAddon => DrinkTags.Any(tag => tag.Contains("Discount"));
	}

	public class Dessert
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
		public IEnumerable<Condiments> Condiments { get; set; }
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
