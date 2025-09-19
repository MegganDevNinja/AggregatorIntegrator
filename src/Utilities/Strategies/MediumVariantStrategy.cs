using Common;
using Humanizer;
using Kiosk.Menu;
using Microsoft.Extensions.Options;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Services;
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

		public MediumVariantStrategy(IUberVariantBuilder uberVariantbuilder, IMrDVariantBuilder mrDVariantBuilder,
			IKioskVariantBuilder kioskVariantBuilder, IOptions<MenuGenerationSettings> settings)
		{
			_uberVariantBuilder = uberVariantbuilder;
			_mrDVariantBuilder = mrDVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
			_settings = settings.Value;
		}

		public UberEatsVariant Create(TSComboMeals comboMeal, Price_Info priceInfo, bool petBottleStore = false)
		{
			var alacarteItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var sideGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			var drinkGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			var sideItems = sideGroup.ComboMealItems?
				.Where(item => _settings.MediumSides.Any(side => side.Contains(item.MenuItemName)))
				.ToList() ?? new List<ComboMealItems>();

			var comboMealItems = alacarteItem?.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
			var name = alacarteItem?.Name ?? string.Empty;

			var isSideAndDip = comboMeal?.Tags?.Any(tag => tag.Contains(MenuSections.SidesAndDips.Humanize())) ?? false;

			return _uberVariantBuilder
				.BuildAlacarteItem(alacarteItem, TSConstants.MediumMeal, comboMeal.ComboMealId.ToString())
				.ConfigureCondiments(name, comboMealItems, comboMeal.IsPromoMeal)
				.ConfigureSides(name, _settings.MediumSides, sideGroup, comboMeal.IsPromoMeal, TSConstants.Large)
				.ConfigureSideCondiments(name, sideItems, TSConstants.Sides)
				.ConfigureDrinks(name, TSConstants.Large, drinkGroup, comboMeal.IsPromoMeal, petBottleStore: petBottleStore)
				.AddModifierGroupsToVariant(isSideAndDip)
				.ConfigureVariantPrice(comboMeal?.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.Medium)
				.BuildVariant();
		}

		public MrDVariant Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu? mrDMenu = default!, bool petBottleStore = false)
		{
			var comboMealId = comboMeal?.ComboMealId.ToString() ?? string.Empty;
			var mainItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var sides = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides)) ?? new ComboGroups();
			var drinks = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks)) ?? new ComboGroups();

			var variant = _mrDVariantBuilder
				.BuildAlacarteItem(mainItem, comboMealId, TSConstants.MediumMeal)
				.ConfigureOptions(mainItem, mrDMenu)
				.PopulateAddons(addons.Where(addon => addon.name.Contains(TSConstants.Medium)).ToList())
				.ConfigureOptions(drinks, mrDMenu, TSConstants.Large, TSConstants.Medium, petBottleStore)
				.ConfigureVariantPrice(comboMeal ?? new TSComboMeals(), TSConstants.MediumMeal)
				.BuildVariant();

			return variant;
				
		}

		public KioskVariant Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu? kioskMenu = default!,
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			var comboMealId = comboMeal?.ComboMealId.ToString() ?? string.Empty;
			var mainItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var sides = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides)) ?? new ComboGroups();
			var drinks = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks)) ?? new ComboGroups();

			var sideItems = sides.ComboMealItems?
				.Where(item => _settings.MediumSides.Any(side => side.Contains(item.MenuItemName)))
				.ToList() ?? new List<ComboMealItems>();

			var variant = _kioskVariantBuilder
				.BuildAlacarteItem(mainItem, comboMealId, TSConstants.MediumMeal)
				.ConfigureOptions(mainItem, kioskMenu: kioskMenu)
				.PopulateOptions(options, TSConstants.Medium)
				.ConfigureVariantPrice(TSConstants.MediumMeal, mainItem, sideItems, drinks.ComboMealItems)
				.BuildVariant();

			return variant;

		}
	}
}
