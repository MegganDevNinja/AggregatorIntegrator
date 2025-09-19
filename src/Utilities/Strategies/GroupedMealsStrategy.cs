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
	public class GroupedMealsStrategy : IVariantListCreationStrategy
	{
		private readonly IUberVariantBuilder _uberVariantBuilder;
		private readonly IMrDVariantBuilder _mrDVariantBuilder;
		private readonly IKioskVariantBuilder _kioskVariantBuilder;
		private readonly MenuGenerationSettings _settings;

		public string Name => TSConstants.GroupedMeals;

		public GroupedMealsStrategy(IUberVariantBuilder uberVariantbuilder, IMrDVariantBuilder mrDVariantBuilder,
			IKioskVariantBuilder kioskVariantBuilder, IOptions<MenuGenerationSettings> settings)
		{
			_uberVariantBuilder = uberVariantbuilder;
			_mrDVariantBuilder = mrDVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
			_settings = settings.Value;
		}

		public List<UberEatsVariant> Create(TSComboMeals comboMeals, Price_Info? priceInfo = default!, bool petBottleStore = false)
		{
			var variants = new List<UberEatsVariant>();
			var alacarteItems = comboMeals?.ComboGroups?.Where(g => !g.Name.Contains(TSConstants.Sides) && !g.Name.Contains(TSConstants.Drinks)).ToList()
				?? new List<ComboGroups>();
			var sideGroup = comboMeals?.ComboGroups?
					.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();
			var drinkGroup = comboMeals?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			var isSideAndDip = comboMeals?.Tags?.Any(tag => tag.Contains(MenuSections.SidesAndDips.Humanize())) ?? false;


			foreach (var alacarteItem in alacarteItems)
			{
				variants.Add(_uberVariantBuilder
						.BuildAlacarteItem(alacarteItem, TSConstants.Only, alacarteItem.ComboMealId)
						.ConfigureCondiments(alacarteItem.Name, alacarteItem.ComboMealItems)
						.AddModifierGroupsToVariant(isSideAndDip)
						.ConfigureGroupedVariantPrice(alacarteItem.ComboMealItems.FirstOrDefault() ?? new ComboMealItems(), priceInfo?.price ?? 0, TSConstants.Only)
						.BuildVariant());

				var mediumSides = sideGroup.ComboMealItems.Where(item => _settings.MediumSides.Any(side => side == item.MenuItemName)).ToList();
				var mediumDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Large)).ToList();
				variants.Add(_uberVariantBuilder
						.BuildAlacarteItem(alacarteItem, TSConstants.MediumMeal, alacarteItem.ComboMealId)
						.ConfigureCondiments(alacarteItem.Name, alacarteItem.ComboMealItems)
						.ConfigureSides(alacarteItem.Name, _settings.MediumSides, sideGroup, sideExclusion: TSConstants.Large)
						.ConfigureSideCondiments(alacarteItem.Name, sideGroup.ComboMealItems, TSConstants.Sides)
						.ConfigureDrinks(alacarteItem.Name, TSConstants.Large, drinkGroup, petBottleStore: petBottleStore)
						.AddModifierGroupsToVariant(isSideAndDip)
						.ConfigureGroupedVariantPrice(alacarteItem.ComboMealItems.FirstOrDefault() ?? new ComboMealItems(), priceInfo?.price ?? 0, TSConstants.Medium,
						mediumSides, mediumDrinks)
						.BuildVariant());

				var largeSides = sideGroup.ComboMealItems.Where(item => _settings.LargeSides.Any(side => side == item.MenuItemName)).ToList();
				var largeDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList();
				variants.Add(_uberVariantBuilder
						.BuildAlacarteItem(alacarteItem, TSConstants.LargeMeal, alacarteItem.ComboMealId)
						.ConfigureCondiments(alacarteItem.Name, alacarteItem.ComboMealItems)
						.ConfigureSides(alacarteItem.Name, _settings.LargeSides, sideGroup, sideExclusion: TSConstants.Medium)
						.ConfigureSideCondiments(alacarteItem.Name, sideGroup.ComboMealItems, TSConstants.Sides)
						.ConfigureDrinks(alacarteItem.Name, TSConstants.Medium, drinkGroup, petBottleStore: petBottleStore)
						.AddModifierGroupsToVariant(isSideAndDip)
						.ConfigureGroupedVariantPrice(alacarteItem.ComboMealItems.FirstOrDefault() ?? new ComboMealItems(), priceInfo?.price ?? 0, TSConstants.Large,
						largeSides, largeDrinks)
						.BuildVariant());
			}

			return variants;
		}

		public List<MrDVariant> Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons, MrDMenu mrDMenu = default!, bool petBottleStore = false)
		{
			var variants = new List<MrDVariant>();
			var alacarteItems = comboMeal?.ComboGroups?.Where(g => !g.Name.Contains(TSConstants.Sides) && !g.Name.Contains(TSConstants.Drinks)).ToList()
				?? new List<ComboGroups>();
			var sideGroup = comboMeal?.ComboGroups?
					.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();
			var drinkGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			foreach(var alacarteItem in alacarteItems)
			{
				variants.Add(_mrDVariantBuilder
				.BuildAlacarteItem(alacarteItem, alacarteItem.ComboMealId, TSConstants.Only)
				.ConfigureOptions(alacarteItem, mrDMenu)
				.ConfigureVariantPrice(TSConstants.Only, alacarteItem ?? new ComboGroups())
				.BuildVariant());

				var mediumSides = sideGroup.ComboMealItems.Where(item => _settings.MediumSides.Any(side => side == item.MenuItemName)).ToList();
				var mediumDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Large)).ToList();
				variants.Add(_mrDVariantBuilder
				.BuildAlacarteItem(alacarteItem, alacarteItem.ComboMealId, TSConstants.MediumMeal)
				.ConfigureOptions(alacarteItem, mrDMenu)
				.PopulateAddons(addons.Where(addon => addon.name.Contains(TSConstants.Medium)).ToList())
				.ConfigureOptions(drinkGroup, mrDMenu, TSConstants.Large, TSConstants.Medium, petBottleStore)
				.ConfigureVariantPrice(TSConstants.MediumMeal, alacarteItem, mediumSides, mediumDrinks)
				.BuildVariant());

				var largeSides = sideGroup.ComboMealItems.Where(item => _settings.LargeSides.Any(side => side == item.MenuItemName)).ToList();
				var largeDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList();
				variants.Add(_mrDVariantBuilder
				.BuildAlacarteItem(alacarteItem, alacarteItem.ComboMealId, TSConstants.LargeMeal)
				.ConfigureOptions(alacarteItem, mrDMenu)
				.PopulateAddons(addons.Where(addon => addon.name.Contains(TSConstants.Large)).ToList())
				.ConfigureOptions(drinkGroup, mrDMenu, TSConstants.Medium, TSConstants.Large, petBottleStore)
				.ConfigureVariantPrice(TSConstants.LargeMeal, alacarteItem, largeSides, largeDrinks)
				.BuildVariant());
			}

			return variants;
		}

		public List<Kiosk.Menu.KioskVariant> Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu kioskMenu = default!,
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			var variants = new List<KioskVariant>();
			var alacarteItems = comboMeal?.ComboGroups?.Where(g => !g.Name.Contains(TSConstants.Sides) && !g.Name.Contains(TSConstants.Drinks)).ToList()
				?? new List<ComboGroups>();
			var sideGroup = comboMeal?.ComboGroups?
					.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();
			var drinkGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			foreach (var alacarteItem in alacarteItems)
			{
				variants.Add(_kioskVariantBuilder
				.BuildAlacarteItem(alacarteItem, comboMeal.ComboMealId.ToString(), TSConstants.Only)
				.ConfigureOptions(alacarteItem, kioskMenu: kioskMenu)
				.ConfigureVariantPrice(TSConstants.Only, alacarteItem)
				.BuildVariant());

				var mediumSides = sideGroup.ComboMealItems.Where(item => _settings.MediumSides.Any(side => side == item.MenuItemName)).ToList();
				var mediumDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Large)).ToList();
				variants.Add(_kioskVariantBuilder
				.BuildAlacarteItem(alacarteItem, comboMeal?.ComboMealId.ToString(), TSConstants.MediumMeal)
				.ConfigureOptions(alacarteItem, kioskMenu: kioskMenu)
				.PopulateOptions(options, TSConstants.Medium)
				.ConfigureVariantPrice(TSConstants.MediumMeal, alacarteItem, mediumSides, mediumDrinks)
				.BuildVariant());

				var largeSides = sideGroup.ComboMealItems.Where(item => _settings.LargeSides.Any(side => side == item.MenuItemName)).ToList();
				var largeDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList();
				variants.Add(_kioskVariantBuilder
				.BuildAlacarteItem(alacarteItem, comboMeal?.ComboMealId.ToString(), TSConstants.LargeMeal)
				.ConfigureOptions(alacarteItem, kioskMenu: kioskMenu)
				.PopulateOptions(options, TSConstants.Large)
				.ConfigureVariantPrice(TSConstants.LargeMeal, alacarteItem, largeSides, largeDrinks)
				.BuildVariant());
			}

			return variants;

		}
	}
}
