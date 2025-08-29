using Common;
using Humanizer;
using Microsoft.Extensions.Options;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Services;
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

		public LargeVariantStrategy(IUberVariantBuilder builder, IMrDVariantBuilder mrDVariantBuilder, IKioskVariantBuilder kioskVariantBuilder, IOptions<MenuGenerationSettings> settings)
		{
			_variantBuilder = builder;
			_mrDVariantBuilder = mrDVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
			_settings = settings.Value;
		}

		public UberEatsVariant Create(ComboMeals1 comboMeal, Price_Info priceInfo)
		{
			var alacarteItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var sideGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			var drinkGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			var sideItems = sideGroup.ComboMealItems?
				.Where(item => _settings.LargeSides.Any(side => side.Contains(item.MenuItemName)))
				.ToList() ?? new List<ComboMealItems>();

			var condiments = alacarteItem?.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
			var name = alacarteItem?.Name ?? string.Empty;

			var isSideAndDip = comboMeal?.Tags?.Any(tag => tag.Contains(MenuSections.SidesAndDips.Humanize())) ?? false;

			return _variantBuilder
				.BuildAlacarteItem(alacarteItem, TSConstants.LargeMeal, comboMeal.ComboMealId.ToString())
				.ConfigureCondiments(name, condiments, comboMeal.IsPromoMeal)
				.ConfigureSides(name, _settings.LargeSides, sideGroup, comboMeal.IsPromoMeal, TSConstants.Medium)
				.ConfigureSideCondiments(name, sideItems, TSConstants.Sides)
				.ConfigureDrinks(name, TSConstants.Medium, drinkGroup, comboMeal.IsPromoMeal)
				.AddModifierGroupsToVariant(isSideAndDip)
				.ConfigureVariantPrice(comboMeal?.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.Large)
				.BuildVariant();
		}

		public MrDVariant Create(ComboMeals1 comboMeal, List<AddOnReference> addons = default!, MrDMenu? mrDMenu = default!)
		{
			var comboMealId = comboMeal?.ComboMealId.ToString() ?? string.Empty;
			var mainItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var sides = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides)) ?? new ComboGroups();
			var drinks = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks)) ?? new ComboGroups();

			var variant = _mrDVariantBuilder
				.BuildAlacarteItem(mainItem, comboMealId, TSConstants.LargeMeal)
				.ConfigureOptions(mainItem, mrDMenu)
				//.ConfigureAddons(sides, TSConstants.Large, comboMealId, mrDMenu)
				.PopulateAddons(addons.Where(addon => addon.name.Contains(TSConstants.Large)).ToList())
				.ConfigureOptions(drinks, mrDMenu, TSConstants.Medium, TSConstants.Large)
				.ConfigureVariantPrice(comboMeal ?? new ComboMeals1(), TSConstants.LargeMeal)
				.BuildVariant();

			return variant;
		}

		public Kiosk.Menu.KioskVariant Create(ComboMeals1 comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, Kiosk.Menu.KioskMenu? menu = default!,
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			var comboMealId = comboMeal?.ComboMealId.ToString() ?? string.Empty;
			var mainItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var sides = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides)) ?? new ComboGroups();
			var drinks = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks)) ?? new ComboGroups();

			var largeSides = sides.ComboMealItems?
				.Where(item => _settings.LargeSides.Any(side => side.Contains(item.MenuItemName)))
				.ToList() ?? new List<ComboMealItems>();
			var largeDrinks = drinks.ComboMealItems.Where(drink => !drink.MenuItemName.Contains(TSConstants.Medium)).ToList()
				?? new List<ComboMealItems>();

			var variant = _kioskVariantBuilder
				.BuildAlacarteItem(mainItem, comboMealId, TSConstants.LargeMeal)
				.ConfigureOptions(mainItem, menu)
				.PopulateOptions(options, TSConstants.Large)
				//.ConfigureAddons(sides, TSConstants.Medium, addons, mrDMenu)
				//.PopulateAddons(addons.Where(addon => addon.name.Contains(TSConstants.Medium)).ToList())
				//.ConfigureOptions(drinks, mrDMenu, TSConstants.Large, TSConstants.Medium)
				.ConfigureVariantPrice(TSConstants.LargeMeal, mainItem, largeSides, largeDrinks)
				.BuildVariant();

			return variant;
		}
	}
}
