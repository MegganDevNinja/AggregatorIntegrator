using Kiosk.Menu;
using PoS.TransactionServices.DTO;
namespace Utilities.Interfaces
{
	public interface IKioskVariantBuilder
	{
		IKioskVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string comboMealId, string variantSize = default!);
		IKioskVariantBuilder ConfigureAddons(ComboGroups comboGroup, string variantSize, ref bool addonSectionCreated, List<AddOnReference> addons, KioskMenu kioskMenu = default!, bool isStandardMeal = false,
			bool isMainGroup = false);
		IKioskVariantBuilder PopulateAddons(List<AddOnReference> addons);
		IKioskVariantBuilder ConfigureMainItem(TSComboMeals comboMeal);
		IKioskVariantBuilder ConfigureOptions(ComboGroups comboGroup, bool settingUpStandardOptions = false, KioskMenu kioskMenu = default!, string excludedVariantSize = default!, 
			string variantSize = default!, List<OptionReference> options = default!);
		IKioskVariantBuilder ConfigureDessertOptions(CondimentsGroups condimentGroups, Action<Option> addOptionToMenu, List<OptionReference> options);
		IKioskVariantBuilder ConfigureStandaloneOptions(List<ComboGroups> comboGroups, bool newVariant, Action<Option> addOptionToMenu, bool isCouponMeal = false);
		IKioskVariantBuilder ConfigureStandaloneOptions(List<ComboGroups> comboGroups, List<OptionReference> options, Action<Option> addOptionToMenu, bool isTwoForDeal = false);
		IKioskVariantBuilder PopulateOptions(List<OptionReference> options, string variant = default!, string groupName = default!);
		IKioskVariantBuilder ConfigureVariantPrice(TSComboMeals comboMeal, string variantSize);
		IKioskVariantBuilder ConfigureVariantPrice(string variantSize, ComboGroups alacarteItem, List<ComboMealItems> sides = default!, List<ComboMealItems> drinks = default!);
		IKioskVariantBuilder ConfigureOutlierItems(ComboGroups comboGroup, TSComboMeals comboMeal);
		KioskVariant BuildVariant();
	}
}
