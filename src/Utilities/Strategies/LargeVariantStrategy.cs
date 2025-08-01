using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Common;
using Microsoft.Extensions.Options;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Services;

namespace Utilities.Strategies
{
	public class LargeVariantStrategy : ISingleVariantCreationStrategy
	{
		private readonly IUberVariantBuilder _variantBuilder;
		private readonly MenuGenerationSettings _settings;

		public string Name => TSConstants.Large;

		public LargeVariantStrategy(IUberVariantBuilder builder, IOptions<MenuGenerationSettings> settings)
		{
			_variantBuilder = builder;
			_settings = settings.Value;
		}

		public Variant Create(ComboMeals1 comboMeal, Price_Info priceInfo)
		{
			var alacarteItem = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var sideGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			var drinkGroup = comboMeal?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();

			var sideItems = sideGroup.ComboMealItems?
				.Where(item => _settings.LargeSides.Any(side => side.Contains(item.MenuItemName)))
				.ToList() ?? new List<ComboMealItems>();

			var condiments = alacarteItem?.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
			var name = alacarteItem?.Name ?? string.Empty;

			return _variantBuilder
				.BuildAlacarteItem(alacarteItem, TSConstants.LargeMeal, comboMeal.ComboMealId)
				.ConfigureCondiments(name, condiments)
				.ConfigureSides(name, _settings.LargeSides, sideGroup)
				.ConfigureSideCondiments(name, sideItems, TSConstants.Sides)
				.ConfigureDrinks(name, TSConstants.Medium, drinkGroup)
				.AddModifierGroupsToVariant()
				.ConfigureVariantPrice(comboMeal?.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.Large)
				.BuildVariant();
		}
	}
}
