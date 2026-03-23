using AggregatorIntegrator.Contracts;
using Kiosk.Menu;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Helpers;
using Utilities.Interfaces;

namespace Utilities.Strategies
{
	public class StandaloneVariantStrategy : ISingleVariantCreationStrategy
	{
		private readonly IUberVariantBuilder _uberVariantBuilder;
		private readonly IMrDVariantBuilder _mrdVariantBuilder;
		private readonly IKioskVariantBuilder _kioskVariantBuilder;

		public StandaloneVariantStrategy(IUberVariantBuilder uberVariantBuilder, IMrDVariantBuilder mrDVariantBuilder, IKioskVariantBuilder kioskVariantBuilder)
		{
			_uberVariantBuilder = uberVariantBuilder;
			_mrdVariantBuilder = mrDVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
		}

		public string Name => TSConstants.StandaloneMeal;

		private List<ComboMealItems> _mainItems = new();
		private List<ComboGroups> _comboGroups = new();
		private ComboGroups _mainItem = new();
		private ComboGroups _sides = new();
		private ComboGroups _drinks = new();


		private void InitializeMealContext(TSComboMeals comboMeal, bool petBottleStore, OrderAggregator aggregator)
		{
			(_mainItems, _comboGroups, _mainItem, _sides, _drinks) = ComboMealHelper.GetStandaloneContext(comboMeal, petBottleStore, aggregator);
		}

		public UberEatsVariant Create(TSComboMeals comboMeal, Price_Info priceInfo, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeal, petBottleStore, OrderAggregator.UberEats);
			var variant = new UberEatsVariant();

			_uberVariantBuilder
				.CreateStandaloneMainItem(comboMeal, _mainItems)
				.ConfigureCondiments(comboMeal.Name, _mainItems);

			int mainItemCount = 0;
			bool isMainGroup = false;
			foreach (var group in _comboGroups)
			{
				mainItemCount++;
				isMainGroup = group.IsMainGroup && mainItemCount == 1;

				_uberVariantBuilder
					.ConfigureComboGroups(group.ComboMealItems.ToList(), group.Name, isMainGroup, comboMeal.Name, petBottleStore)
					.ConfigureSideCondiments(comboMeal.Name, group.ComboMealItems.ToList(), group.Name);
			}

			variant = _uberVariantBuilder
				.AddStandaloneModifierGroups(comboMeal.IsKingSizeCmb, comboMeal.IsChickenOnBone)
				.ConfigureVariantPrice(comboMeal?.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.StandaloneMeal)
				.BuildVariant();

			return variant;
		}

		public MrDVariant Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu? mrDMenu = default!, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeal, petBottleStore, OrderAggregator.MrD);

			var variant = new MrDVariant();
			var addonList = new List<MrD.Menu.AddOnReference>();
			bool addonSectionCreated = false;

			if (comboMeal.IsKingSizeCmb || comboMeal.IsMegaKingBox || comboMeal.IsChickenOnBone)
			{
				var addonItems = _comboGroups;
				var options = comboMeal.ComboGroups.Except(addonItems).ToList();

				_mrdVariantBuilder
					.ConfigureMainItem(comboMeal);

				int mainItemCount = 0;

				foreach (var addonItem in addonItems)
				{
					mainItemCount++;
					var isMainGroup = addonItem.IsMainGroup && mainItemCount == 1;

					_mrdVariantBuilder
						.ConfigureAddons(addonItem, TSConstants.StandaloneMeal, ref addonSectionCreated, addonList, mrDMenu, isMainGroup: isMainGroup);
				}

				mainItemCount = 0;
				foreach (var option in options)
				{
					mainItemCount++;
					var isMainGroup = option.IsMainGroup && mainItemCount == 1;

					option.ComboMealItems = ComboMealHelper.FilterDrinks(option.ComboMealItems, TSConstants.StandaloneMeal, comboMeal.IsPromoMeal, petBottleStore);

					_mrdVariantBuilder
							.ConfigureOptions(option, option.ComboMealItems, mrDMenu, TSConstants.StandaloneMeal, comboMeal.IsChickenOnBone, isMainGroup);
				}

				variant = _mrdVariantBuilder
					.ConfigureVariantPrice(comboMeal ?? new TSComboMeals(), TSConstants.StandaloneMeal)
					.BuildVariant();
			}
			else
			{
				var excluded = new[] { _mainItem, _sides, _drinks };
				var remainingGroups = comboMeal?.ComboGroups
					.Where(g => !excluded.Contains(g))
					.ToList();
				var addon = remainingGroups?.Where(group => group.ComboMealItems.Any(item => item.CondimentsGroups.Condiments.Any())).ToList() ?? new List<ComboGroups>();
				var options = remainingGroups?.Except(addon).ToList();

				variant = _mrdVariantBuilder
					.BuildAlacarteItem(_mainItem, (comboMeal?.ComboMealId.ToString() ?? string.Empty))
					.ConfigureOptions(_mainItem, mrDMenu: mrDMenu)
					.ConfigureAddons(_sides, TSConstants.StandaloneMeal, ref addonSectionCreated, addonList, mrDMenu)
					.ConfigureAddons(addon?.FirstOrDefault() ?? new ComboGroups(), TSConstants.StandaloneMeal, ref addonSectionCreated, addonList, mrDMenu)
					.ConfigureOptions(_drinks, _drinks.ComboMealItems, mrDMenu: mrDMenu, variantSize: TSConstants.StandaloneMeal)
					.ConfigureOptions(options?.FirstOrDefault() ?? new ComboGroups(), options.FirstOrDefault()?.ComboMealItems, mrDMenu: mrDMenu, variantSize: TSConstants.StandaloneMeal)
					.ConfigureVariantPrice(comboMeal ?? new TSComboMeals(), TSConstants.StandaloneMeal)
					.BuildVariant();
			}

			return variant;
		}

		public KioskVariant Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu? kioskMenu = default!,
		List<Kiosk.Menu.OptionReference> options = default!)
		{
			var variant = new KioskVariant();

			var mainItems = comboMeal?.ComboGroups?.Where(g => g.IsMainGroup || (g.IsMainItem && !comboMeal.IsMegaKingBox)).ToList() ?? new List<ComboGroups>();
			var sidesAndDrinks = comboMeal?.ComboGroups.Where(group => group.Name == TSConstants.Sides || group.Name == TSConstants.Drinks)
				.ToList() ?? new List<ComboGroups>();
			var miscellaneousGroups = comboMeal?.ComboGroups.Except(mainItems).Except(sidesAndDrinks).ToList() ?? new List<ComboGroups>();
			var groupsWithoutOptions = miscellaneousGroups?.Where(group =>
				!options.Any(option => option.name.Contains(group.Name)) && !group.Name.Contains(TSConstants.SidesKingJr)).ToList() ?? new List<ComboGroups>();

			if (comboMeal.IsCoupon)
			{
				variant = _kioskVariantBuilder
					.ConfigureMainItem(comboMeal)
					.ConfigureStandaloneOptions(comboMeal.ComboGroups, false, (option) => kioskMenu.options.Add(option), comboMeal.IsCoupon)
					.ConfigureVariantPrice(comboMeal, TSConstants.StandaloneMeal)
					.BuildVariant();

				return variant;
			}

			if (mainItems.Count == 1)
			{
				_kioskVariantBuilder
					.ConfigureMainItem(comboMeal)
					.ConfigureOptions(mainItems?.FirstOrDefault(), kioskMenu: kioskMenu);
			}
			else
			{
				_kioskVariantBuilder
					.ConfigureStandaloneOptions(mainItems, true, (option) => kioskMenu.options.Add(option));
			}

			foreach (var group in comboMeal.ComboGroups.Where(group => !group.IsMainGroup &&
			!groupsWithoutOptions.Any(group.Equals) && !group.IsMainItem))
			{
				_kioskVariantBuilder
				.PopulateOptions(options, TSConstants.StandaloneMeal, group.Name);
			}

			if (groupsWithoutOptions.Any())
			{
				_kioskVariantBuilder
					.ConfigureStandaloneOptions(groupsWithoutOptions, false, (option) => kioskMenu.options.Add(option));
			}

			variant = _kioskVariantBuilder
				.ConfigureVariantPrice(comboMeal, TSConstants.StandaloneMeal)
				.BuildVariant();

			return variant;
		}
	}
}
