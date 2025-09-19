using System.Linq;
using Kiosk.Menu;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using PoS.TransactionServices.Orders;
using UberEats.Menu;
using Utilities.Services;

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

		public UberEatsVariant Create(TSComboMeals comboMeal, Price_Info priceInfo, bool petBottleStore = false)
		{
			var variant = new UberEatsVariant();

			_uberVariantBuilder
				.CreateStandaloneMainItem(comboMeal, comboMeal.ComboGroups.FirstOrDefault(group => group.IsMainItem)?.ComboMealItems.ToList() ?? new List<ComboMealItems>())
				.ConfigureCondiments(comboMeal.Name, comboMeal.ComboGroups.FirstOrDefault(group => group.IsMainItem)?.ComboMealItems.ToList() ?? new List<ComboMealItems>());

			var comboGroups = !comboMeal.IsKingSizeCmb && !comboMeal.IsMegaKingBox
				? comboMeal?.ComboGroups.Where(group => !group.IsMainGroup).ToList() ?? new List<ComboGroups>()
				: comboMeal?.ComboGroups ?? new List<ComboGroups>();

			int mainItemCount = 0;
			bool isMainGroup = false;
			foreach (var group in comboGroups)
			{
				mainItemCount++;
				isMainGroup = group.IsMainGroup && mainItemCount == 1;

				_uberVariantBuilder
					.ConfigureComboGroups(group.ComboMealItems.ToList(), group.Name, isMainGroup, comboMeal.Name, petBottleStore)
					.ConfigureSideCondiments(comboMeal.Name, group.ComboMealItems.ToList(), group.Name);	
			}

			variant = _uberVariantBuilder
				.AddStandaloneModifierGroups(comboMeal.IsKingSizeCmb)
				.ConfigureVariantPrice(comboMeal?.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.StandaloneMeal)
				.BuildVariant();

			return variant;
		}

		public MrDVariant Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu? mrDMenu = default!, bool petBottleStore = false)
		{
			var variant = new MrDVariant();
			var addonList = new List<MrD.Menu.AddOnReference>();
			bool addonSectionCreated = false;
			if (comboMeal.IsKingSizeCmb || comboMeal.IsMegaKingBox)
			{
				var addonItems = comboMeal.ComboGroups.Where(group => group.ComboMealItems.Any(item => item.CondimentsGroups.Condiments.Any())).ToList();
				var options = comboMeal.ComboGroups.Except(addonItems).ToList();
				_mrdVariantBuilder
					.ConfigureMainItem(comboMeal);

				int mainItemCount = 0;

				foreach(var addonItem in addonItems)
				{
					mainItemCount++;
					var isMainGroup = addonItem.IsMainGroup && mainItemCount == 1;
					
					_mrdVariantBuilder
						.ConfigureAddons(addonItem, TSConstants.StandaloneMeal, ref addonSectionCreated, addonList, mrDMenu, isMainGroup: isMainGroup);
				}

				foreach(var option in options)
				{
					_mrdVariantBuilder
							.ConfigureOptions(option, mrDMenu, TSConstants.StandaloneMeal, variantSize: TSConstants.StandaloneMeal, petBottleStore: petBottleStore);
				}
				
				variant = _mrdVariantBuilder
					.ConfigureVariantPrice(comboMeal ?? new TSComboMeals(), TSConstants.StandaloneMeal)
					.BuildVariant();
			}
			else
			{
				var comboMealId = comboMeal?.ComboMealId.ToString() ?? string.Empty;
				var mainItem = comboMeal?.ComboGroups?.FirstOrDefault(g => g.IsMainGroup) ?? new ComboGroups();
				var sides = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides)) ?? new ComboGroups();
				var drinks = comboMeal?.ComboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks)) ?? new ComboGroups();
				var excluded = new[] { mainItem, sides, drinks };
				var remainingGroups = comboMeal?.ComboGroups
					.Where(g => !excluded.Contains(g))
					.ToList();
				var addon = remainingGroups?.Where(group => group.ComboMealItems.Any(item => item.CondimentsGroups.Condiments.Any())) ?? new List<ComboGroups>();
				var options = remainingGroups?.Except(addon);

				variant = _mrdVariantBuilder
					.BuildAlacarteItem(mainItem, comboMealId)
					.ConfigureOptions(mainItem, mrDMenu)
					.ConfigureAddons(sides, TSConstants.StandaloneMeal, ref addonSectionCreated,addonList, mrDMenu)
					.ConfigureAddons(addon?.FirstOrDefault(), TSConstants.StandaloneMeal, ref addonSectionCreated, addonList, mrDMenu)
					.ConfigureOptions(drinks, mrDMenu, TSConstants.StandaloneMeal, variantSize: TSConstants.StandaloneMeal, petBottleStore: petBottleStore)
					.ConfigureOptions(options?.FirstOrDefault(), mrDMenu, variantSize: TSConstants.StandaloneMeal)
					.ConfigureVariantPrice(comboMeal ?? new TSComboMeals(), TSConstants.StandaloneMeal)
					.BuildVariant();
			}

			return variant;
		}

        public KioskVariant Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu? kioskMenu = default!,
        List<Kiosk.Menu.OptionReference> options = default!)
		{
			var variant = new KioskVariant();
			var comboMealId = comboMeal?.ComboMealId.ToString() ?? string.Empty;
			var mainItems = comboMeal?.ComboGroups?.Where(g => g.IsMainGroup || (g.IsMainItem && !comboMeal.IsMegaKingBox)).ToList() ?? new List<ComboGroups>();
			var sidesAndDrinks = comboMeal?.ComboGroups.Where(group => group.Name == TSConstants.Sides || group.Name == TSConstants.Drinks)
				.ToList() ?? new List<ComboGroups>();
			var miscellaneousGroups = comboMeal?.ComboGroups.Except(mainItems).Except(sidesAndDrinks).ToList() ?? new List<ComboGroups>();
			var groupsWithoutOptions = miscellaneousGroups?.Where(group => 
				!options.Any(option => option.name.Contains(group.Name)) && !group.Name.Contains(TSConstants.SidesKingJr)).ToList() ?? new List<ComboGroups>();

			if(comboMeal.IsCoupon)
			{
				variant = _kioskVariantBuilder
					.ConfigureMainItem(comboMeal)
					.ConfigureStandaloneOptions(comboMeal.ComboGroups, false, (option) => kioskMenu.options.Add(option), comboMeal.IsCoupon)
					.ConfigureVariantPrice(comboMeal, TSConstants.StandaloneMeal)
					.BuildVariant();

				return variant;
			}

			if(mainItems.Count == 1)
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
