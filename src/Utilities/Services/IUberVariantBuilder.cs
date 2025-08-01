using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PoS.TransactionServices.DTO;
using UberEats.Menu;

namespace Utilities.Services
{
	public interface IUberVariantBuilder
	{
		IUberVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string variantSize, int comboMealId);
		IUberVariantBuilder ConfigureCondiments(string mealName, List<ComboMealItems> comboMealItems);
		IUberVariantBuilder ConfigureSides(string mealName, List<string> sides, ComboGroups comboGroup);
		IUberVariantBuilder ConfigureSideCondiments(string comboMealName, List<ComboMealItems> comboMealItems, string comboGroupName);
		IUberVariantBuilder ConfigureDrinks(string mealName, string excludedVariantSize, ComboGroups comboGroup);
		IUberVariantBuilder AddModifierGroupsToVariant();
		IUberVariantBuilder ConfigureVariantPrice(List<ComboGroups> comboGroups, int mainItemPrice, string variantSize);
		IUberVariantBuilder ConfigureGroupedVariantPrice(ComboMealItems alacarteItem, int mainItemPrice, string variantSize, List<ComboMealItems> sides = default!, List<ComboMealItems> drinks = default!);
		IUberVariantBuilder CreateStandaloneMainItem(ComboMeals1 comboMeals, List<ComboMealItems> comboMealItems);
		IUberVariantBuilder ConfigureComboGroups(List<ComboMealItems> comboMealItems, string comboGroupName, string comboMealName);
		IUberVariantBuilder ConfigureOutlierItems(ComboMeals1 comboMeals, ComboGroups comboGroup);
		IUberVariantBuilder AddStandaloneModifierGroups(bool isNotKingSizeCombo);
		Variant BuildVariant();
	}
}
