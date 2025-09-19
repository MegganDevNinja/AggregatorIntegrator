using Humanizer;
using Kiosk.Menu;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Services;
using static Utilities.Enums;

namespace Utilities.Strategies
{
	public class AlaCarteVariantStrategy : ISingleVariantCreationStrategy
	{
		private readonly IUberVariantBuilder _uberVariantBuilder;
		private readonly IMrDVariantBuilder _mrdVariantBuilder;
		private readonly IKioskVariantBuilder _kioskVariantBuilder;

		public string Name => TSConstants.Only;

		public AlaCarteVariantStrategy(IUberVariantBuilder uberVariantBuilder, IMrDVariantBuilder mrdVariantBuilder, IKioskVariantBuilder kioskVariantBuilder)
		{
			_uberVariantBuilder = uberVariantBuilder;
			_mrdVariantBuilder = mrdVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
		}

		public UberEatsVariant Create(TSComboMeals comboMeal, Price_Info priceInfo, bool petBottleStore = false)
		{
			var group = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var comboItems = group.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
			var name = group.Name ?? string.Empty;
			var isSideAndDip = comboMeal?.Tags?.Any(tag => tag.Contains(MenuSections.SidesAndDips.Humanize())) ?? false;

			return _uberVariantBuilder
				.BuildAlacarteItem(group, TSConstants.Only, comboMeal.ComboMealId.ToString())
				.ConfigureCondiments(name, comboItems, comboMeal.IsPromoMeal)
				.AddModifierGroupsToVariant(isSideAndDip)
				.ConfigureVariantPrice(comboMeal.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.Only)
				.BuildVariant();
		}

		public MrDVariant Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu? mrDMenu = default!, bool petBottleStore = false)
		{
			var group = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var comboItems = group.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
			var name = group.Name ?? string.Empty;
			var isSideAndDip = comboMeal?.Tags?.Any(tag => tag.Contains(MenuSections.SidesAndDips.Humanize())) ?? false;

			return _mrdVariantBuilder
				.BuildAlacarteItem(group, comboMeal.ComboMealId.ToString(), TSConstants.Only)
				.ConfigureOptions(group, mrDMenu)
				.ConfigureVariantPrice(comboMeal ?? new TSComboMeals(), TSConstants.Only)
				.BuildVariant();
		}

		public KioskVariant Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu? kioskMenu = default!,
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			var mainItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var comboItems = mainItem.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
			var name = mainItem.Name ?? string.Empty;
			var isSideAndDip = comboMeal?.Tags?.Any(tag => tag.Contains(MenuSections.SidesAndDips.Humanize())) ?? false;

			return _kioskVariantBuilder
				.BuildAlacarteItem(mainItem, comboMeal.ComboMealId.ToString(), TSConstants.Only)
				.ConfigureOptions(mainItem, kioskMenu: kioskMenu, options: options)
				.ConfigureVariantPrice(TSConstants.Only, mainItem)
				.BuildVariant();
		}
	}
}
