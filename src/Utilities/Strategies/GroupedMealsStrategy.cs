using Common;
using Humanizer;
using Kiosk.Menu;
using Microsoft.Extensions.Options;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Services;
using Utilities.Helpers;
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

		private List<ComboGroups> _alacarteItems = new();
		private List<ComboMealItems> _mediumSides = new();
		private List<ComboMealItems> _mediumDrinks = new();
		private List<ComboMealItems> _largeSides = new();
		private List<ComboMealItems> _largeDrinks = new();
		private ComboGroups _drinks = new();
		private bool _isSideAndDip = false;

		public GroupedMealsStrategy(IUberVariantBuilder uberVariantbuilder, IMrDVariantBuilder mrDVariantBuilder,
			IKioskVariantBuilder kioskVariantBuilder, IOptions<MenuGenerationSettings> settings)
		{
			_uberVariantBuilder = uberVariantbuilder;
			_mrDVariantBuilder = mrDVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
			_settings = settings.Value;
		}

		private void InitializeMealContext(TSComboMeals comboMeal, bool petBottleStore)
		{
			(_alacarteItems, _mediumSides, _mediumDrinks, _largeSides, _largeDrinks, _isSideAndDip, _drinks) = 
				ComboMealHelper.GetGroupedMealsContext(comboMeal, _settings, petBottleStore);
		}

		public List<UberEatsVariant> Create(TSComboMeals comboMeals, Price_Info? priceInfo = default!, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeals, petBottleStore);
			var variants = new List<UberEatsVariant>();

			foreach (var alacarteItem in _alacarteItems)
			{
				var defaultItem = ComboMealHelper.GetLowestDefaultItem(alacarteItem.ComboMealItems);
				var defaultPrice = ComboMealHelper.GetDefaultPrice(defaultItem);

				variants.Add(_uberVariantBuilder
						.BuildAlacarteItem(alacarteItem, TSConstants.Only, alacarteItem.ComboMealId)
						.ConfigureCondiments(alacarteItem.Name, alacarteItem.ComboMealItems)
						.AddModifierGroupsToVariant(false)
						.ConfigureGroupedVariantPrice(defaultItem, priceInfo?.price ?? 0, TSConstants.Only)
						.BuildVariant());

				variants.Add(_uberVariantBuilder
						.BuildAlacarteItem(alacarteItem, TSConstants.MediumMeal, alacarteItem.ComboMealId)
						.ConfigureCondiments(alacarteItem.Name, alacarteItem.ComboMealItems)
						.ConfigureSides(alacarteItem.Name, _mediumSides)
						.ConfigureSideCondiments(alacarteItem.Name, _mediumSides, TSConstants.Sides)
						.ConfigureDrinks(alacarteItem.Name, _mediumDrinks, TSConstants.Medium)
						.AddModifierGroupsToVariant(_isSideAndDip)
						.ConfigureGroupedVariantPrice(alacarteItem.ComboMealItems.FirstOrDefault() ?? new ComboMealItems(), priceInfo?.price ?? 0, TSConstants.Medium,
						_mediumSides, _mediumDrinks)
						.BuildVariant());

				variants.Add(_uberVariantBuilder
						.BuildAlacarteItem(alacarteItem, TSConstants.LargeMeal, alacarteItem.ComboMealId)
						.ConfigureCondiments(alacarteItem.Name, alacarteItem.ComboMealItems)
						.ConfigureSides(alacarteItem.Name, _largeSides)
						.ConfigureSideCondiments(alacarteItem.Name, _largeSides, TSConstants.Sides)
						.ConfigureDrinks(alacarteItem.Name, _largeDrinks, TSConstants.Large, petBottleStore: petBottleStore)
						.AddModifierGroupsToVariant(_isSideAndDip)
						.ConfigureGroupedVariantPrice(alacarteItem.ComboMealItems.FirstOrDefault() ?? new ComboMealItems(), priceInfo?.price ?? 0, TSConstants.Large,
						_largeSides, _largeDrinks)
						.BuildVariant());
			}

			return variants;
		}

		public List<MrDVariant> Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons, MrDMenu mrDMenu = default!, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeal, petBottleStore);
			var variants = new List<MrDVariant>();

			foreach(var alacarteItem in _alacarteItems)
			{
				variants.Add(_mrDVariantBuilder
				.BuildAlacarteItem(alacarteItem, alacarteItem.ComboMealId, TSConstants.Only)
				.ConfigureOptions(alacarteItem, mrDMenu: mrDMenu)
				.ConfigureVariantPrice(TSConstants.Only, alacarteItem ?? new ComboGroups())
				.BuildVariant());

				variants.Add(_mrDVariantBuilder
				.BuildAlacarteItem(alacarteItem, alacarteItem.ComboMealId, TSConstants.MediumMeal)
				.ConfigureOptions(alacarteItem, mrDMenu: mrDMenu)
				.PopulateAddons(addons.Where(addon => addon.name.Contains(TSConstants.Medium)).ToList())
				.ConfigureOptions(_drinks, _mediumDrinks, mrDMenu)
				.ConfigureVariantPrice(TSConstants.MediumMeal, alacarteItem, _mediumSides, _mediumDrinks)
				.BuildVariant());

				variants.Add(_mrDVariantBuilder
				.BuildAlacarteItem(alacarteItem, alacarteItem.ComboMealId, TSConstants.LargeMeal)
				.ConfigureOptions(alacarteItem, mrDMenu: mrDMenu)
				.PopulateAddons(addons.Where(addon => addon.name.Contains(TSConstants.Large)).ToList())
				.ConfigureOptions(_drinks, _largeDrinks, mrDMenu)
				.ConfigureVariantPrice(TSConstants.LargeMeal, alacarteItem, _largeSides, _largeDrinks)
				.BuildVariant());
			}

			return variants;
		}

		public List<Kiosk.Menu.KioskVariant> Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu kioskMenu = default!,
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			var variants = new List<KioskVariant>();

			foreach (var alacarteItem in _alacarteItems)
			{
				variants.Add(_kioskVariantBuilder
				.BuildAlacarteItem(alacarteItem, comboMeal.ComboMealId.ToString(), TSConstants.Only)
				.ConfigureOptions(alacarteItem, kioskMenu: kioskMenu)
				.ConfigureVariantPrice(TSConstants.Only, alacarteItem)
				.BuildVariant());

				variants.Add(_kioskVariantBuilder
				.BuildAlacarteItem(alacarteItem, comboMeal?.ComboMealId.ToString(), TSConstants.MediumMeal)
				.ConfigureOptions(alacarteItem, kioskMenu: kioskMenu)
				.PopulateOptions(options, TSConstants.Medium)
				.ConfigureVariantPrice(TSConstants.MediumMeal, alacarteItem, _mediumSides, _mediumDrinks)
				.BuildVariant());

				variants.Add(_kioskVariantBuilder
				.BuildAlacarteItem(alacarteItem, comboMeal?.ComboMealId.ToString(), TSConstants.LargeMeal)
				.ConfigureOptions(alacarteItem, kioskMenu: kioskMenu)
				.PopulateOptions(options, TSConstants.Large)
				.ConfigureVariantPrice(TSConstants.LargeMeal, alacarteItem, _largeSides, _largeDrinks)
				.BuildVariant());
			}

			return variants;

		}
	}
}
