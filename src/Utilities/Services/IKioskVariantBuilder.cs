using Kiosk.Menu;
using PoS.TransactionServices.DTO;
namespace Utilities.Services
{
	public interface IKioskVariantBuilder
	{
		IKioskVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string comboMealId, string variantSize = default!);
		IKioskVariantBuilder ConfigureAddons(ComboGroups comboGroup, string variantSize, ref bool addonSectionCreated, List<AddOnReference> addons, KioskMenu kioskMenu = default!, bool isStandardMeal = false,
			bool isMainGroup = false);
		IKioskVariantBuilder PopulateAddons(List<AddOnReference> addons);
		IKioskVariantBuilder ConfigureMainItem(ComboMeals1 comboMeal);
		IKioskVariantBuilder ConfigureOptions(ComboGroups comboGroup, KioskMenu kioskMenu = default!, string excludedVariantSize = default!, 
			string variantSize = default!, List<OptionReference> options = default!);
		IKioskVariantBuilder ConfigureStandaloneOptions(List<ComboGroups> comboGroups, bool newVariant);
		IKioskVariantBuilder ConfigureStandaloneOptions(List<ComboGroups> comboGroups, List<OptionReference> options, Action<Option> addOptionToMenu, bool isTwoForDeal = false);
		IKioskVariantBuilder PopulateOptions(List<OptionReference> options, string variant, string groupName = default!);
		IKioskVariantBuilder ConfigureVariantPrice(ComboMeals1 comboMeal, string variantSize);
		IKioskVariantBuilder ConfigureVariantPrice(string variantSize, ComboGroups alacarteItem, List<ComboMealItems> sides = default!, List<ComboMealItems> drinks = default!);
		IKioskVariantBuilder ConfigureOutlierItems(ComboGroups comboGroup);
		KioskVariant BuildVariant();
	}
}
