using Humanizer;
using Kiosk.Menu;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Interfaces;
using static Utilities.Enums;

namespace Utilities.Strategies
{
	public class OutlierItemsStrategy : IVariantListCreationStrategy
	{
		private readonly IUberVariantBuilder _uberVariantBuilder;
		private readonly IMrDVariantBuilder _mrDVariantBuilder;
		private readonly IKioskVariantBuilder _kioskVariantBuilder;
		public OutlierItemsStrategy(IUberVariantBuilder uberVariantBuilder, IMrDVariantBuilder mrDVariantBuilder, IKioskVariantBuilder kioskVariantBuilder)
		{
			_uberVariantBuilder = uberVariantBuilder;
			_mrDVariantBuilder = mrDVariantBuilder;
			_kioskVariantBuilder = kioskVariantBuilder;
		}
		public string Name => TSConstants.Outlier;

		public List<UberEatsVariant> Create(TSComboMeals comboMeal, Price_Info? priceInfo = default!, bool petBottleStore = false)
		{
			var variants = new List<UberEatsVariant>();
			var isSideAndDip = comboMeal?.Tags?.Any(tag => tag.Contains(MenuSections.SidesAndDips.Humanize())) ?? false;

			foreach (var comboGroup in comboMeal.ComboGroups)
			{
				variants.Add(_uberVariantBuilder
				.ConfigureOutlierItems(comboMeal, comboGroup, priceInfo.price)
				.ConfigureOutlierCondiments(comboMeal, comboGroup)
				.AddModifierGroupsToVariant(isSideAndDip)
				.BuildVariant());
			}

			return variants;
		}

		public List<MrDVariant> Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu mrDMenu = default!, bool petBottleStore = false)
		{
			var variants = new List<MrDVariant>();
			
			foreach(var group in comboMeal?.ComboGroups)
			{
				variants.Add(_mrDVariantBuilder
				.ConfigureOutlierItems(group)
				.ConfigureOptions(group, mrDMenu: mrDMenu)
				.BuildVariant());
			}

			return variants;
		}

		public List<Kiosk.Menu.KioskVariant> Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, Kiosk.Menu.KioskMenu kioskMenu = default!, 
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			var variants = new List<KioskVariant>();
			var variantInclusion = comboMeal.Name.Contains(TSConstants.Fries)
				? "SACHET"
				: string.Empty;

			foreach (var group in comboMeal?.ComboGroups)
			{
				_kioskVariantBuilder
				.ConfigureOutlierItems(group, comboMeal);

				if (comboMeal.IsDessert)
					_kioskVariantBuilder
						.ConfigureDessertOptions(group.CondimentGroups, (m) => kioskMenu.options.Add(m), options);

				var variant = _kioskVariantBuilder
					.PopulateOptions(options, variant: variantInclusion)
					.BuildVariant();

				variants.Add(variant);
			}
			
			
			return variants;
		}
	}
}
