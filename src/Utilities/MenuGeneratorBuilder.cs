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
			if(!noShakes)
			{
				if(!_tsMenu.Sections.Any(section => section.StrippedTitle == MenuSections.Shakes.Humanize()))
				{
					_tsMenu.Sections.Add(new Section
					{
						Title = MenuSections.Shakes.Humanize(),
						SectionItems = _tsMenu?.Sections.Where(section => section.StrippedTitle == MenuSections.Desserts.Humanize())
							?.SelectMany(x => x.SectionItems.Where(item => item.ItemName.Contains("Shake"))).ToList()
							?? new List<SectionItems>()
					});

					_tsMenu?.Sections.RemoveAll(x => x.StrippedTitle == MenuSections.Desserts.Humanize());
				}
			}
			else
			{
				_tsMenu.Sections.RemoveAll(x => x.StrippedTitle == MenuSections.Desserts.Humanize() || x.StrippedTitle == MenuSections.Shakes.Humanize());
			}

			return this;
		}

		public IMenuGeneratorBuilder ConfigurePromos()
		{
			var promo = _menuGenerationSettings.SectionMappings
							.FirstOrDefault(x => x.Title == MenuSections.UpcomingPromos.Humanize()) ?? new MenuGenerationSettings.Section();

			if (promo.Items.Any() && promo.Items is not null)
			{
				var promoItemsMeals = _tsMenu.Sections.SelectMany(section => section.SectionItems.Where(sectionItem => promo.Items.Any(item =>
											string.Equals(item, sectionItem.ItemName.Replace("Meal", "").Trim(), StringComparison.OrdinalIgnoreCase))));

				var existingPromoSection = _tsMenu.Sections.Where(x => x.Title == Constants.UpcomingPromos);
				if (!existingPromoSection.Any())
				{
					_tsMenu.Sections.Add(new Section
					{
						Title = Constants.UpcomingPromos,
						SectionItems = promoItemsMeals.Distinct().ToList()
					});
				}
			}

			return this;
		}

		public IMenuGeneratorBuilder ConfigureEspressoBeverages()
		{
			_tsMenu.Sections.Add(new Section
			{
				Title = Constants.EspressoBeverage,
				SectionItems = _tsMenu.Sections.Where(section => section.StrippedTitle == MenuSections.Beverages.Humanize())
				.SelectMany(beverage => beverage.SectionItems.Where(item => item.Tags.Any(tag => tag.Contains(TSConstants.HotBeverages))))
				.ToList()
			});

			return this;
		}

		public ILookup<string, MealItem> BuildItems() => _formattedItems;
		public TSMenu BuildMenu() => _tsMenu;
	}
}
