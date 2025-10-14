using Humanizer;
using Kiosk.Menu;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Helpers;
using Utilities.Interfaces;
using static Utilities.Enums;

namespace Utilities.Strategies
{
	public class AlaCarteVariantStrategy : ISingleVariantCreationStrategy
	{
		private readonly IUberVariantBuilder _uberVariantBuilder;
		private readonly IMrDVariantBuilder _mrdVariantBuilder;
		private readonly IKioskVariantBuilder _kioskVariantBuilder;

		public string Name => TSConstants.Only;

		private ComboGroups _mainItem = new();
		private List<ComboMealItems> _comboItems = new();
		private string _name = string.Empty;
		private bool _isSideAndDip = false;

		public AlaCarteVariantStrategy(IUberVariantBuilder uberVariantBuilder, IMrDVariantBuilder mrdVariantBuilder, IKioskVariantBuilder kioskVariantBuilder)
		{
			_uberVariantBuilder = uberVariantBuilder;
			_mrdVariantBuilder = mrdVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
		}

		private void InitializeMealContext(TSComboMeals comboMeal)
		{
			(_mainItem, _comboItems, _name, _isSideAndDip) = ComboMealHelper.GetAlacarteContext(comboMeal);
		}

		public UberEatsVariant Create(TSComboMeals comboMeal, Price_Info priceInfo, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeal);

			return _uberVariantBuilder
				.BuildAlacarteItem(_mainItem, TSConstants.Only, comboMeal.ComboMealId.ToString())
				.ConfigureCondiments(_name, _comboItems, comboMeal.IsPromoMeal)
				.AddModifierGroupsToVariant(_isSideAndDip)
				.ConfigureVariantPrice(comboMeal.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.Only)
				.BuildVariant();
		}

		public MrDVariant Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu? mrDMenu = default!, bool petBottleStore = false)
		{
			InitializeMealContext(comboMeal);

			return _mrdVariantBuilder
				.BuildAlacarteItem(_mainItem, comboMeal.ComboMealId.ToString(), TSConstants.Only)
				.ConfigureOptions(_mainItem, _mainItem.ComboMealItems, mrDMenu: mrDMenu)
				.ConfigureVariantPrice(comboMeal ?? new TSComboMeals(), TSConstants.Only)
				.BuildVariant();
		}

		public KioskVariant Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu? kioskMenu = default!,
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			InitializeMealContext(comboMeal);

			return _kioskVariantBuilder
				.BuildAlacarteItem(_mainItem, comboMeal.ComboMealId.ToString(), TSConstants.Only)
				.ConfigureOptions(_mainItem, kioskMenu: kioskMenu, options: options)
				.ConfigureVariantPrice(TSConstants.Only, _mainItem)
				.BuildVariant();
		}
	}
}
