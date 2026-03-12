using AggregatorIntegrator.Contracts;
using Common;
using Humanizer;
using PoS.TransactionServices.DTO;
using static Utilities.Enums;

namespace Utilities.Helpers
{
	public static class ComboMealHelper
	{
		public readonly record struct AlacarteVariantContext(ComboGroups Group, List<ComboMealItems> ComboItems, string Name, bool IsSideAndDip);

		public static AlacarteVariantContext GetAlacarteContext(TSComboMeals comboMeal)
		{
			var mainItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var items = mainItem.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
			var name = mainItem.Name ?? string.Empty;
			var isSideAndDip = comboMeal?.Tags?.Any(t => t.Contains(MenuSections.SidesAndDips.Humanize())) ?? false;
			return new AlacarteVariantContext(mainItem, items, name, isSideAndDip);
		}

		public readonly record struct GroupedVariantContext(List<ComboGroups> AlacarteItems, List<ComboMealItems> MediumSides, List<ComboMealItems> MediumDrinks,
			List<ComboMealItems> LargeSides, List<ComboMealItems> LargeDrinks, bool IsSideAndDip, ComboGroups Drinks);

		public static GroupedVariantContext GetGroupedMealsContext(TSComboMeals comboMeal, MenuGenerationSettings settings, bool petBottleStore)
		{
			var alacarteItems = comboMeal?.ComboGroups?.Where(g => !g.Name.Contains(TSConstants.Sides) && !g.Name.Contains(TSConstants.Drinks)).ToList()
				?? new List<ComboGroups>();
			var sideGroup = comboMeal?.ComboGroups?
					.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();
			var drinkGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			var mediumSides = sideGroup.ComboMealItems.Where(item => settings.MediumSides.Any(side => side == item.MenuItemName)).ToList();
			var mediumDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Large)).ToList();
			mediumDrinks = FilterDrinks(mediumDrinks, TSConstants.Medium, comboMeal.IsPromoMeal, petBottleStore);

			var largeSides = sideGroup.ComboMealItems.Where(item => settings.LargeSides.Any(side => side == item.MenuItemName)).ToList();
			var largeDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList();
			largeDrinks = FilterDrinks(largeDrinks, TSConstants.Large, comboMeal.IsPromoMeal, petBottleStore);

			var isSideAndDip = comboMeal?.Tags?.Any(tag => tag.Contains(MenuSections.SidesAndDips.Humanize())) ?? false;

			return new GroupedVariantContext(alacarteItems, mediumSides, mediumDrinks, largeSides, largeDrinks, isSideAndDip, drinkGroup);
		}

		public readonly record struct StandardVariantContext(ComboGroups AlacarteItem, List<ComboMealItems> LargeSides, List<ComboMealItems> LargeDrinks,
			ComboGroups Drinks, ComboGroups MiscellaneousItem = default!);

		public static StandardVariantContext GetStandardMealsContext(TSComboMeals comboMeal, MenuGenerationSettings settings, bool petBottleStore, string variant)
		{
			var alacarteItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var sideGroup = comboMeal?.ComboGroups?
					.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();
			var drinkGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			var mediumSides = comboMeal.IsPromoMeal
				? sideGroup.ComboMealItems.Where(item => item.IsMediumDefault).ToList()
				: sideGroup.ComboMealItems.Where(item => settings.MediumSides.Any(side => side == item.MenuItemName)).ToList();
			var mediumDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Large)).ToList();
			mediumDrinks = FilterDrinks(mediumDrinks, TSConstants.Medium, comboMeal.IsPromoMeal, petBottleStore);

			var largeSides = comboMeal.IsPromoMeal
				? sideGroup.ComboMealItems.Where(item => item.IsLargeDefault).ToList()
				: sideGroup.ComboMealItems.Where(item => settings.LargeSides.Any(side => side == item.MenuItemName)).ToList();
			var largeDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList();
			largeDrinks = FilterDrinks(largeDrinks, TSConstants.Large, comboMeal.IsPromoMeal, petBottleStore);

			var miscellaneousItem = comboMeal.ComboGroups.FirstOrDefault(group => !group.IsMainGroup && !group.Name.Contains(TSConstants.Sides) && !group.Name.Contains(TSConstants.Drinks))
				?? null;

			if (variant == TSConstants.Medium)
				return new StandardVariantContext(alacarteItem, mediumSides, mediumDrinks, drinkGroup, miscellaneousItem);
			else
				return new StandardVariantContext(alacarteItem, largeSides, largeDrinks, drinkGroup, miscellaneousItem);
		}

		public readonly record struct StandaloneContext(List<ComboMealItems> MainItems, List<ComboGroups> ComboGroups, ComboGroups MainItem,
			ComboGroups Sides, ComboGroups Drinks);

		public static StandaloneContext GetStandaloneContext(TSComboMeals comboMeal, bool petBottleStore, OrderAggregator aggregator)
		{
			var comboGroups = new List<ComboGroups>();
			var mainItems = comboMeal.ComboGroups.FirstOrDefault(group => group.IsMainGroup)?.ComboMealItems.ToList() ?? new List<ComboMealItems>();
			var mainItem = comboMeal?.ComboGroups?.FirstOrDefault(g => g.IsMainGroup) ?? new ComboGroups();
			var sideGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();
			var drinkGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			drinkGroup.ComboMealItems = FilterDrinks(drinkGroup.ComboMealItems, TSConstants.StandaloneMeal, comboMeal.IsPromoMeal, petBottleStore);

			if (aggregator == OrderAggregator.UberEats)
			{
				comboGroups = !comboMeal.IsKingSizeCmb && !comboMeal.IsMegaKingBox && !comboMeal.IsChickenOnBone
				? comboMeal?.ComboGroups.Where(group => !group.IsMainGroup).ToList() ?? new List<ComboGroups>()
				: comboMeal?.ComboGroups ?? new List<ComboGroups>();
			}

			if (aggregator == OrderAggregator.MrD)
			{
				comboGroups = comboMeal?.ComboGroups.Where(group => group.ComboMealItems.Any(item => item.CondimentsGroups.Condiments.Any())
				&& !group.Name.Contains(TSConstants.Drinks)).ToList();
			}

			return new StandaloneContext(mainItems, comboGroups, mainItem, sideGroup, drinkGroup);
		}

		/// <summary>
		/// Gets the lowest default item from a list of combo meal items based on tags.
		/// </summary>
		public static ComboMealItems GetLowestDefaultItem(List<ComboMealItems> comboMealItems)
		{
			if (comboMealItems == null || !comboMealItems.Any())
				return new ComboMealItems();

			var lowestTag = comboMealItems
				.SelectMany(item => item.Tags.Any() ? item.Tags : Enumerable.Empty<string>())
				.Where(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase))
				.OrderBy(tag => int.TryParse(tag.Substring(TSConstants.Default.Length).Trim(), out var num) ? num : int.MaxValue)
				.FirstOrDefault() ?? string.Empty;

			return comboMealItems.FirstOrDefault(item => item.Tags.Any(tag => tag.Contains(lowestTag))) ?? new ComboMealItems();
		}

		/// <summary>
		/// Gets the default price of a combo meal item.
		/// </summary>
		public static decimal GetDefaultPrice(ComboMealItems defaultItem)
		{
			return (decimal?)defaultItem?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0;
		}


		/// <summary>
		/// Filters drinks based on size or other criteria.
		/// </summary>
		public static List<ComboMealItems> FilterDrinks(List<ComboMealItems> drinks, string drinkSize, bool isPromoMeal, bool petBottleStore)
		{
			var promoDrink = GetLowestDefaultItem(drinks);
			return isPromoMeal
				? new List<ComboMealItems> { promoDrink }
				: !petBottleStore || drinkSize == TSConstants.Medium
				? drinks.Where(drink => !drink.MenuItemName.Contains("500ml")).ToList()
				: drinks ?? new List<ComboMealItems>();
		}
	}
}
