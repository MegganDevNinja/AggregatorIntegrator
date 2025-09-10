using Common;
using Humanizer;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using PoS.TransactionServices.DTO;
using Utilities.Services;
using static PoS.TransactionServices.Menus.MenuSummariesResponse;
using static Utilities.Enums;

namespace Utilities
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

        public IMenuGeneratorBuilder GetSectionItems(Section section)
        {
            switch (section.StrippedTitle.DehumanizeTo<MenuSections>())
            {
                case MenuSections.SidesAndDips:
                    _sectionItems = _tsMenu.ComboMeals.Where(meal => section.SectionItems.Any(item => item.ItemName == meal.Name))
                    .ToList();
                    _sectionItems.AddRange(
                    _tsMenu.OutlierProducts
                    .Where(x => section.SectionItems.Any(y => y.MenuItemId == x.ALaCarte.MenuItemId))
                    .GroupBy(item => TSConstants.OutlierGroups.FirstOrDefault(sideGroup => item.Name.Contains(sideGroup)))
                    .Select(product => new ComboMeals
                    {
                        Name = product?.Key ?? string.Empty,
                        SectionTitle = section.Title,
                        ALaCarte = product?.FirstOrDefault(name => name.Name.Contains(TSConstants.Small)) ?? new Meal(),
                        MediumMeal = product?.FirstOrDefault(name => name.Name.Contains(TSConstants.Medium)) ?? new Meal(),
                        LargeMeal = product?.FirstOrDefault(name => name.Name.Contains(TSConstants.Large)) ?? new Meal()
                    })
                    .ToList());
                    break;
                case MenuSections.Beverages:
                    _sectionItems = _tsMenu.Beverages.Where(beverage => section.SectionItems.Any(item => item.ItemName == beverage.Name
					&& item.Tags.Any(tag => tag.Contains(TSConstants.ColdBeverages))))
                    .Select(beverage =>
                    new ComboMeals
                    {
                        Beverages = new List<Drinks> { beverage }
                    }).ToList();
                    break;
				case MenuSections.Shakes:
					_sectionItems = _tsMenu.Beverages.Where(beverage => section.SectionItems.Any(item => item.ItemName == beverage.Name
					&& beverage.DrinkTags.Any(tag => !tag.Contains(MenuSections.Desserts.Humanize()))))
					.Select(beverage =>
					new ComboMeals
					{
						Beverages = new List<Drinks> { beverage }
					}).ToList();
					break;
				case MenuSections.KingValueMeals:
                    _sectionItems = _tsMenu.ComboMeals.Where(meal => section.SectionItems.Any(item => item.ItemName == meal.Name))
                    .ToList();
                    // Append the burgers (main items) of these meals:
                    var alacarteBurgers = _sectionItems
                        .Where(item => item is not null && item.UnconventionalMeals is not null)
                        .SelectMany(item => item.UnconventionalMeals
                            .Where(meal => meal.IsMainItem))
						.OfType<ComboGroups>()
                        .ToList();
					_sectionItems.AddRange(alacarteBurgers.SelectMany(burger => burger.ComboMealItems.Select(item => new ComboMeals
					{
						Name = burger.Name,
						ALaCarte = new Meal
						{

							Name = item.MenuItemName,
							ALaCarte = new ALaCarte
							{
								MenuItemId = item.MenuRefId,
								Description = item.Description,
								ImageUrl = item.ImageUrl,
								CondimentGroups = item.CondimentsGroups,
								Prices = item.AlaCarteItemPrices.ToList()
							}
						}
					})));
					break;
				case MenuSections.EspressoBeverages:
					_sectionItems = _tsMenu.Beverages.Where(item => item.DrinkTags.Any(tag => tag.Contains(TSConstants.HotBeverages))
					&& !TSConstants.ExcludedEspressoBeverages.Any(item.Name.Contains))
						.Select(beverage =>
							new ComboMeals
							{
								Beverages = new List<Drinks> { beverage }
							}).ToList();
					break;
                default:
                    _sectionItems = _tsMenu.ComboMeals.Where(meal => section.SectionItems.Any(item => item.ItemName == meal.Name)).ToList();
                    break;
            }

            return this;
        }

		public IMenuGeneratorBuilder FormatSectionItems(Section section)
		{
			switch (section.StrippedTitle.DehumanizeTo<MenuSections>())
			{
				case MenuSections.FamilyMeals:
				case MenuSections.KidsJuniorMeals:
				case MenuSections.Coupons:
					_formattedItems = FormatItemsToLookup(_sectionItems.Where(meal => meal.UnconventionalMeals.Any())
						.Select(meal => meal).ToList());
					break;
				case MenuSections.KingValueMeals:
					_formattedItems = FormatItemsToLookup(_sectionItems.Where(meal => meal.UnconventionalMeals.Any() || meal.ALaCarte is not null)
						.Select(meal => meal).ToList());
					break;
				default:
					_formattedItems = FormatItemsToLookup(_sectionItems.ToList());
					break;
			}

			return this;
		}


		private ILookup<string, MealItem> FormatItemsToLookup(List<ComboMeals> sectionMeals, string? section = null)
		{
			var test = sectionMeals.SelectMany(item => item.Beverages.Select(bev => bev.Name));
			return sectionMeals.Any(item => item.Beverages.Any())
				? sectionMeals
					.SelectMany(beverage => beverage.Beverages)
					.ToLookup(beverage => TSConstants.BeverageExclusions.Replace(beverage.Name, "").Trim(), beverage => (MealItem)beverage)
				: sectionMeals
					.ToLookup(item => TSConstants.SideGroups.FirstOrDefault(sideGroup => item.Name.Contains(sideGroup)) ?? item.Name, item => (MealItem)item);
		}

		public IMenuGeneratorBuilder ConfigureShakes(bool noShakes)
		{
			var shakesSection = _tsMenu.Sections.FirstOrDefault(section => section.StrippedTitle == MenuSections.Desserts.Humanize())
				?? new Section();

			if(!noShakes)
			{
				if(!shakesSection.ComboMeals.Any())
				{
					_tsMenu.Sections.Add(new Section
					{
						Title = MenuSections.Shakes.Humanize(),
						ComboMeals = _tsMenu.TSComboMeals.Where(combo => combo.Name.Contains("Shake")).ToList()
					});
				}
				else
				{
					shakesSection.Title = MenuSections.Shakes.Humanize();
					RemoveShakesFromBeverages(shakesSection);
				}
			}
			else
			{
				RemoveShakesFromBeverages(shakesSection);
				_tsMenu.Sections.Remove(shakesSection);
			}

			return this;
		}

		private void RemoveShakesFromBeverages(Section shakesSection)
		{
			_tsMenu.Sections.FirstOrDefault(section => section.StrippedTitle == MenuSections.Beverages.Humanize())
								?.ComboMeals.RemoveAll(shake => shakesSection.ComboMeals.Any(combo => combo.Name.Contains(shake.Name)));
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
						if(group.ComboMealItems is not null && group.ComboMealItems.Any())
						{
							group.ComboMealItems.RemoveAll(item =>
							item.Tags.Any(tag => tag.Contains(TSConstants.HotBeverages, StringComparison.OrdinalIgnoreCase)));
						}
					});
			}

			return this;
		}

		private void ConfigureAggregatorEspressoBeverages()
		{
			_tsMenu.Sections.Where(section => section.StrippedTitle == MenuSections.EspressoBeverages.Humanize())
								.Select(comboMeals => comboMeals.ComboMeals.Where(item => !TSConstants.ExcludedEspressoBeverages.Any(item.Name.Contains)));

			_tsMenu.Sections
				.SelectMany(section => section.ComboMeals)
				.SelectMany(comboMeal => comboMeal.ComboGroups)
				.Where(group => group.Name.Contains(TSConstants.Drinks))
				.ToList()
				.ForEach(group =>
				{
					group.ComboMealItems = group.ComboMealItems
						.Where(item => !TSConstants.ExcludedEspressoBeverages.Any(item.MenuItemName.Contains))
						.ToList();
				});
		}

		public IMenuGeneratorBuilder ConfigureGroupedMeals()
		{
			var groupedMeals = _tsMenu.Sections
				.Where(section => section.StrippedTitle == MenuSections.SidesAndDips.Humanize())
				.SelectMany(section => section.ComboMeals)
				.ToLookup(meal => TSConstants.SideGroups
					.FirstOrDefault(group => meal.Name.Contains(group, StringComparison.OrdinalIgnoreCase)));

			// Remove the existing section for Sides and Dips without grouping
			_tsMenu.Sections.RemoveAll(section => section.StrippedTitle == MenuSections.SidesAndDips.Humanize());

			// Flatten the grouped meals into a list of ComboMeals with GroupName and GroupedComboMeals
			var flattenedGroupedMeals = new List<TSComboMeals>();

			foreach (var group in groupedMeals)
			{
				flattenedGroupedMeals.Add(new TSComboMeals
				{
					GroupName = group.Key ?? string.Empty,
					GroupedComboMeals = group.ToList()
				});
			}

			// Add the new Sides & Dips section with grouped meals
			_tsMenu.Sections.Add(new Section
			{
				Title = MenuSections.SidesAndDips.Humanize(),
				ComboMeals = flattenedGroupedMeals
			});

			return this;
		}

		public IMenuGeneratorBuilder ConfigureGroupedBeverages()
		{
			GroupColdBeverages();
			GroupShakes();

			return this;
		}

		private void GroupColdBeverages()
		{
			var groupedBeverages = _tsMenu.Sections
							.Where(section => section.StrippedTitle == MenuSections.ColdBeverages.Humanize())
							.SelectMany(section => section.ComboMeals)
							.ToLookup(beverage => TSConstants.BeverageExclusions.Replace(beverage.Name, "").Trim());

			// Remove the existing section for Beverages without grouping
			_tsMenu.Sections.RemoveAll(section => section.StrippedTitle == MenuSections.ColdBeverages.Humanize());

			// Flatten the grouped beverages into a list of ComboMeals with GroupName and GroupedComboMeals
			var flattenedGroupedBev = new List<TSComboMeals>();

			foreach (var group in groupedBeverages)
			{
				flattenedGroupedBev.Add(new TSComboMeals
				{
					GroupName = group.Key ?? string.Empty,
					GroupedComboMeals = group.ToList()
				});
			}

			// Add the new Beverages section with grouped beverages
			_tsMenu.Sections.Add(new Section
			{
				Title = MenuSections.ColdBeverages.Humanize(),
				ComboMeals = flattenedGroupedBev
			});
		}

		private void GroupShakes()
		{
			var groupedShakes = _tsMenu.Sections
							.Where(section => section.StrippedTitle == MenuSections.Shakes.Humanize())
							.SelectMany(section => section.ComboMeals)
							.ToLookup(beverage => TSConstants.BeverageExclusions.Replace(beverage.Name, "").Trim());

			// Remove the existing section for Beverages without grouping
			_tsMenu.Sections.RemoveAll(section => section.StrippedTitle == MenuSections.Shakes.Humanize());

			// Flatten the grouped beverages into a list of ComboMeals with GroupName and GroupedComboMeals
			var flattenedGroupedShakes = new List<TSComboMeals>();

			foreach (var group in groupedShakes)
			{
				flattenedGroupedShakes.Add(new TSComboMeals
				{
					GroupName = group.Key ?? string.Empty,
					GroupedComboMeals = group.ToList()
				});
			}

			// Add the new Beverages section with grouped beverages
			_tsMenu.Sections.Add(new Section
			{
				Title = MenuSections.Shakes.Humanize(),
				ComboMeals = flattenedGroupedShakes
			});
		}

		public ILookup<string, MealItem> BuildItems() => _formattedItems;
		public TSMenu BuildMenu() => _tsMenu;
	}
}
