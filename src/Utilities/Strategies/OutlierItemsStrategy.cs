using Humanizer;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Services;
using static Utilities.Enums;

namespace Utilities.Strategies
{
	public class OutlierItemsStrategy : IVariantListCreationStrategy
	{
		private readonly IUberVariantBuilder _uberVariantBuilder;
		private readonly IMrDVariantBuilder _mrDVariantBuilder;
		public OutlierItemsStrategy(IUberVariantBuilder uberVariantBuilder, IMrDVariantBuilder mrDVariantBuilder)
		{
			_uberVariantBuilder = uberVariantBuilder;
			_mrDVariantBuilder = mrDVariantBuilder;
		}
		public string Name => TSConstants.Outlier;

		public List<UberEatsVariant> Create(ComboMeals1 comboMeal, Price_Info? priceInfo = default!)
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

		public List<MrDVariant> Create(ComboMeals1 comboMeal, List<AddOnReference> addons = default!, MrDMenu mrDMenu = default!)
		{
			var variants = new List<MrDVariant>();
			
			foreach(var group in comboMeal?.ComboGroups)
			{
				variants.Add(_mrDVariantBuilder
				.ConfigureOutlierItems(group)
				.ConfigureOptions(group, mrDMenu)
				.BuildVariant());
			}

			return variants;
		}

		public List<Kiosk.Menu.KioskVariant> Create(ComboMeals1 comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, Kiosk.Menu.KioskMenu menu = default!, 
			List<Kiosk.Menu.OptionReference> options = default!)
		{
			throw new NotImplementedException();
		}
	}
}
