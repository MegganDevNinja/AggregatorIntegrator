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
	public class MediumVariantStrategy : ISingleVariantCreationStrategy
	{
		private readonly IUberVariantBuilder _uberVariantBuilder;
		private readonly IMrDVariantBuilder _mrDVariantBuilder;
		private readonly IKioskVariantBuilder _kioskVariantBuilder;
		private readonly MenuGenerationSettings _settings;

		public string Name => TSConstants.MediumMeal;

		private ComboGroups _alacarteItem = new();
		private List<ComboMealItems> _mediumSides = new();
		private List<ComboMealItems> _mediumDrinks = new();
		private ComboGroups _drinks = new();
		private ComboGroups _miscellaneousItem = new();

		public MediumVariantStrategy(IUberVariantBuilder uberVariantbuilder, IMrDVariantBuilder mrDVariantBuilder,
			IKioskVariantBuilder kioskVariantBuilder, IOptions<MenuGenerationSettings> settings)
		{
			_uberVariantBuilder = uberVariantbuilder;
			_mrDVariantBuilder = mrDVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
			_settings = settings.Value;
		}

		private void InitializeMealContext(TSComboMeals comboMeal, bool petBottleStore)
		{
			(_alacarteItem, _mediumSides, _mediumDrinks, _drinks, _miscellaneousItem) = ComboMealHelper.GetStandardMealsContext(comboMeal, _settings, petBottleStore, TSConstants.Medium);
		}

		public UberEatsVariant Create(TSComboMeals comboMeal, Price_Info priceInfo, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeal, petBottleStore);

			return _uberVariantBuilder
				.BuildAlacarteItem(_alacarteItem, TSConstants.MediumMeal, comboMeal.ComboMealId.ToString())
				.ConfigureCondiments(_alacarteItem.Name, _alacarteItem.ComboMealItems, comboMeal.IsPromoMeal)
				.ConfigureSides(_alacarteItem.Name, _mediumSides, comboMeal.IsPromoMeal)
				.ConfigureSideCondiments(_alacarteItem.Name, _mediumSides, TSConstants.Sides)
				.ConfigureDrinks(_alacarteItem.Name, _mediumDrinks, TSConstants.Medium, comboMeal.IsPromoMeal, petBottleStore)
				.ConfigureMiscellaneousItem(_miscellaneousItem?.Name ?? string.Empty, _miscellaneousItem?.ComboMealItems ?? null)
				.AddModifierGroupsToVariant(isSideAndDip: false)
				.ConfigureVariantPrice(comboMeal?.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.Medium)
				.BuildVariant();
		}

		public MrDVariant Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu? mrDMenu = default!, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeal, petBottleStore);

			var variant = _mrDVariantBuilder
				.BuildAlacarteItem(_alacarteItem, (comboMeal?.ComboMealId.ToString() ?? string.Empty), TSConstants.MediumMeal)
				.ConfigureOptions(_alacarteItem, _alacarteItem.ComboMealItems, mrDMenu: mrDMenu)
				.PopulateAddons(addons.Where(addon => addon.name.Contains(TSConstants.Medium)).ToList())
				.ConfigureOptions(_drinks, _mediumDrinks, mrDMenu)
				.ConfigureOptions(_miscellaneousItem ?? null, _miscellaneousItem?.ComboMealItems ?? null, mrDMenu)
				.ConfigureVariantPrice(comboMeal ?? new TSComboMeals(), TSConstants.MediumMeal)
				.BuildVariant();

			return variant;

		}

		public KioskVariant Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu? kioskMenu = default!,
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			InitializeMealContext(comboMeal, petBottleStore: false);

			var variant = _kioskVariantBuilder
				.BuildAlacarteItem(_alacarteItem, comboMeal.ComboMealId.ToString(), TSConstants.MediumMeal)
				.ConfigureOptions(_alacarteItem, kioskMenu: kioskMenu)
				.PopulateOptions(options, TSConstants.Medium)
				.ConfigureVariantPrice(TSConstants.MediumMeal, _alacarteItem, _mediumSides, _mediumDrinks)
				.BuildVariant();

			return variant;

		}
	}
}
