using Common;
using Humanizer;
using Kiosk.Menu;
using Microsoft.Extensions.Options;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Helpers;
using Utilities.Interfaces;
using static Utilities.Enums;

namespace Utilities.Strategies
{
	public class LargeVariantStrategy : ISingleVariantCreationStrategy
	{
		private readonly IUberVariantBuilder _variantBuilder;
		private readonly IMrDVariantBuilder _mrDVariantBuilder;
		private readonly IKioskVariantBuilder _kioskVariantBuilder;
		private readonly MenuGenerationSettings _settings;

		public string Name => TSConstants.LargeMeal;

		private ComboGroups _alacarteItem = new();
		private List<ComboMealItems> _largeSides = new();
		private List<ComboMealItems> _largeDrinks = new();
		private ComboGroups _drinks = new();
		private ComboGroups _miscellaneousItem = new();

		public LargeVariantStrategy(IUberVariantBuilder builder, IMrDVariantBuilder mrDVariantBuilder, IKioskVariantBuilder kioskVariantBuilder, IOptions<MenuGenerationSettings> settings)
		{
			_variantBuilder = builder;
			_mrDVariantBuilder = mrDVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
			_settings = settings.Value;
		}

		private void InitializeMealContext(TSComboMeals comboMeal, bool petBottleStore)
		{
			(_alacarteItem, _largeSides, _largeDrinks, _drinks, _miscellaneousItem) = ComboMealHelper.GetStandardMealsContext(comboMeal, _settings, petBottleStore, TSConstants.Large);
		}

		public UberEatsVariant Create(TSComboMeals comboMeal, Price_Info priceInfo, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeal, petBottleStore);

			return _variantBuilder
				.BuildAlacarteItem(_alacarteItem, TSConstants.LargeMeal, comboMeal.ComboMealId.ToString())
				.ConfigureCondiments(_alacarteItem.Name, _alacarteItem.ComboMealItems, comboMeal.IsPromoMeal)
				.ConfigureSides(_alacarteItem.Name, _largeSides, comboMeal.IsPromoMeal)
				.ConfigureSideCondiments(_alacarteItem.Name, _largeSides, TSConstants.Sides)
				.ConfigureDrinks(_alacarteItem.Name, _largeDrinks, TSConstants.Large, comboMeal.IsPromoMeal, petBottleStore: petBottleStore)
				.ConfigureMiscellaneousItem(_miscellaneousItem?.Name ?? string.Empty, _miscellaneousItem?.ComboMealItems ?? null)
				.AddModifierGroupsToVariant(isSideAndDip: false)
				.ConfigureVariantPrice(comboMeal?.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.Large)
				.BuildVariant();
		}

		public MrDVariant Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu? mrDMenu = default!, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeal, petBottleStore);

			var variant = _mrDVariantBuilder
				.BuildAlacarteItem(_alacarteItem, comboMeal.ComboMealId.ToString(), TSConstants.LargeMeal)
				.ConfigureOptions(_alacarteItem, mrDMenu: mrDMenu)
				.PopulateAddons(addons.Where(addon => addon.name.Contains(TSConstants.Large)).ToList())
				.ConfigureOptions(_drinks, _largeDrinks, mrDMenu)
				.ConfigureOptions(_miscellaneousItem ?? null, _miscellaneousItem?.ComboMealItems ?? null, mrDMenu)
				.ConfigureVariantPrice(comboMeal ?? new TSComboMeals(), TSConstants.LargeMeal)
				.BuildVariant();

			return variant;
		}

		public Kiosk.Menu.KioskVariant Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, Kiosk.Menu.KioskMenu? menu = default!,
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			InitializeMealContext(comboMeal, petBottleStore: false);

			var variant = _kioskVariantBuilder
				.BuildAlacarteItem(_alacarteItem, comboMeal.ComboMealId.ToString(), TSConstants.LargeMeal)
				.ConfigureOptions(_alacarteItem, kioskMenu: menu)
				.PopulateOptions(options, TSConstants.Large)
				.ConfigureVariantPrice(TSConstants.LargeMeal, _alacarteItem, _largeSides, _largeDrinks)
				.BuildVariant();

			return variant;
		}
	}
}
