using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MrD.Menu;
using PoS.TransactionServices.DTO;

namespace Utilities.Services
{
	public interface IMrDVariantBuilder
	{
		IMrDVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string comboMealId, string variantSize = default!);
		IMrDVariantBuilder ConfigureAddons(ComboGroups comboGroup, string variantSize, ref bool addonSectionCreated,  List<AddOnReference> addons , MrDMenu mrDMenu = default!, bool isStandardMeal = false, 
			bool isMainGroup = false);
		IMrDVariantBuilder PopulateAddons(List<AddOnReference> addons);
		IMrDVariantBuilder ConfigureMainItem(TSComboMeals comboMeal);
		IMrDVariantBuilder ConfigureOptions(ComboGroups comboGroup, MrDMenu mrDMenu = default!, string excludedVariantSize = default!, string variantSize = default!,
			bool petBottleStore = false);
		IMrDVariantBuilder ConfigureVariantPrice(TSComboMeals comboMeal, string variantSize);
		IMrDVariantBuilder ConfigureVariantPrice(string variantSize, ComboGroups alacarteItem, List<ComboMealItems> sides = default!, List<ComboMealItems> drinks = default!);
		IMrDVariantBuilder ConfigureOutlierItems(ComboGroups comboGroup);
		MrDVariant BuildVariant();
	}
}
