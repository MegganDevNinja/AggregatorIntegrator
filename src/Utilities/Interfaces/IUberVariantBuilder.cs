using PoS.TransactionServices.DTO;
using UberEats.Menu;


namespace Utilities.Interfaces
{
	public interface IUberVariantBuilder
	{
		IUberVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string variantSize, string comboMealId);
		IUberVariantBuilder ConfigureCondiments(string mealName, List<ComboMealItems> comboMealItems, bool isPromoMeal = false);
		IUberVariantBuilder ConfigureSides(string mealName, List<ComboMealItems> sides, bool isPromoMeal = false);
		IUberVariantBuilder ConfigureSideCondiments(string comboMealName, List<ComboMealItems> comboMealItems, string comboGroupName);
		IUberVariantBuilder ConfigureDrinks(string mealName, List<ComboMealItems> drinks, string drinkSize, bool isPromoMeal = false, bool petBottleStore = false);
		IUberVariantBuilder ConfigureMiscellaneousItem(string mealName, List<ComboMealItems> items);
		IUberVariantBuilder AddModifierGroupsToVariant(bool isSideAndDip = false);
		IUberVariantBuilder ConfigureVariantPrice(List<ComboGroups> comboGroups, int mainItemPrice, string variantSize);
		IUberVariantBuilder ConfigureGroupedVariantPrice(ComboMealItems alacarteItem, int mainItemPrice, string variantSize, List<ComboMealItems> sides = default!, List<ComboMealItems> drinks = default!);
		IUberVariantBuilder CreateStandaloneMainItem(TSComboMeals comboMeals, List<ComboMealItems> comboMealItems);
		IUberVariantBuilder ConfigureComboGroups(List<ComboMealItems> comboMealItems, string comboGroupName, bool isMainGroup, string comboMealName, bool petBottleStore);
		IUberVariantBuilder ConfigureOutlierItems(TSComboMeals comboMeals, ComboGroups comboGroup, int mainItemPrice);
		IUberVariantBuilder ConfigureOutlierCondiments(TSComboMeals outlierMeal, ComboGroups comboGroup);
		IUberVariantBuilder AddStandaloneModifierGroups(bool isKingSizeCmb, bool isChickenOnBone);
		UberEatsVariant BuildVariant();
	}
}
