using Common;
using Humanizer;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using PoS.TransactionServices.DTO;
using Utilities.Interfaces;
using static Utilities.Enums;

namespace Utilities.MenuBase
{
	public class MenuGeneratorBuilder : IMenuGeneratorBuilder
	{
		private List<ComboMeals> _sectionItems = new();
		private ILookup<string, MealItem> _formattedItems = Enumerable.Empty<MealItem>().ToLookup(m => m.Name);
		private readonly IFeatureManager _featureManager;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private TSMenu _tsMenu = new();

		public MenuGeneratorBuilder(IFeatureManager featureManager, IOptions<MenuGenerationSettings> menuGenerationSettings)
		{
			_featureManager = featureManager;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}


		public IMenuGeneratorBuilder InjectPopulatedMenu(TSMenu tsMenu)
		{
			_tsMenu = tsMenu;

			return this;
		}

		public IMenuGeneratorBuilder ConfigurePromos()
		{
			var promoSection = _menuGenerationSettings.SectionMappings
							.FirstOrDefault(x => x.Title == MenuSections.UpcomingPromos.Humanize()) ?? new MenuGenerationSettings.Section();

			if (promoSection.Items.Any() && promoSection.Items is not null)
			{
				var promoItemsMeals = _tsMenu.Sections.SelectMany(section => section.ComboMeals.Where(comboMeal => !string.IsNullOrEmpty(comboMeal.Name)
				&& promoSection.Items.Any(item =>
											string.Equals(item, comboMeal.Name.Replace("Meal", "").Trim(), StringComparison.OrdinalIgnoreCase))));

				var existingPromoSection = _tsMenu.Sections.Where(x => x.Title == Constants.UpcomingPromos);
				if (!existingPromoSection.Any())
				{
					_tsMenu.Sections.Add(new Section
					{
						OrderIndex = 31,
						Title = Constants.UpcomingPromos,
						ComboMeals = promoItemsMeals.Distinct().ToList()
					});
				}
			}

			return this;
		}

		public IMenuGeneratorBuilder ConfigureEspressoBeverages(string rvcRef)
		{
			var beveragesSection = _tsMenu.Sections.FirstOrDefault(section => section.StrippedTitle == MenuSections.Beverages.Humanize());
			var espressoBeverages = beveragesSection is not null
				? beveragesSection.ComboMeals
				.Where(meal => meal.Tags.Any(tag => tag.Contains(TSConstants.HotBeverages, StringComparison.OrdinalIgnoreCase)))
				.ToList()
				: new List<TSComboMeals>();

			if (rvcRef == TSConstants.MrDRevenueCentre)
			{
				if (espressoBeverages.Any())
				{
					_tsMenu.Sections.Add(new Section
					{
						OrderIndex = 31,
						Title = MenuSections.EspressoBeverages.Humanize(),
						ComboMeals = espressoBeverages.Where(item => !TSConstants.ExcludedEspressoBeverages.Any(item.Name.Contains)).ToList()
					});
				}
				beveragesSection
					?.ComboMeals.RemoveAll(espresso => espressoBeverages.Contains(espresso));

			}
			else
			{
				beveragesSection
					?.ComboMeals.RemoveAll(espresso => espressoBeverages.Contains(espresso));

				_tsMenu.Sections
					.SelectMany(s => s.ComboMeals ?? Enumerable.Empty<TSComboMeals>())
					.SelectMany(m => m.ComboGroups ?? Enumerable.Empty<ComboGroups>())
					.ToList()
					.ForEach(group =>
					{
						if (group.ComboMealItems is not null && group.ComboMealItems.Any())
						{
							group.ComboMealItems.RemoveAll(item =>
							item.Tags.Any(tag => tag.Contains(TSConstants.HotBeverages, StringComparison.OrdinalIgnoreCase)));
						}
					});
			}

			return this;
		}

		public TSMenu BuildMenu() => _tsMenu;
	}
}
