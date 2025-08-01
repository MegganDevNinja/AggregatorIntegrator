using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Bolt.Menu;
using Common;
using Microsoft.Extensions.Options;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Orders;
using UberEats.Menu;
using Utilities.Services;

namespace Utilities.Strategies
{
	public class GroupedMealsStrategy : IVariantListCreationStrategy
	{
		private readonly IUberVariantBuilder _variantBuilder;
		private readonly MenuGenerationSettings _settings;

		public string Name => TSConstants.GroupedMeals;

		public GroupedMealsStrategy(IUberVariantBuilder builder, IOptions<MenuGenerationSettings> settings)
		{
			_variantBuilder = builder;
			_settings = settings.Value;
		}

		public List<Variant> Create(ComboMeals1 comboMeals, Price_Info? priceInfo = default!)
		{
			var variants = new List<Variant>();
			var alacarteItems = comboMeals?.ComboGroups?.Where(g => !g.Name.Contains(TSConstants.Sides) && !g.Name.Contains(TSConstants.Drinks)).ToList()
				?? new List<ComboGroups>();
			var sideGroup = comboMeals?.ComboGroups?
					.FirstOrDefault(g => g.Name.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();
			var drinkGroup = comboMeals?.ComboGroups?
				.FirstOrDefault(g => g.Name.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)) ?? new ComboGroups();


			foreach(var alacarteItem in alacarteItems)
			{
				variants.Add(_variantBuilder
						.BuildAlacarteItem(alacarteItem, TSConstants.Only, comboMeals.ComboMealId)
						.ConfigureCondiments(alacarteItem.Name, alacarteItem.ComboMealItems)
						.AddModifierGroupsToVariant()
						.ConfigureGroupedVariantPrice(alacarteItem.ComboMealItems.FirstOrDefault() ?? new ComboMealItems(), priceInfo?.price ?? 0, TSConstants.Only)
						.BuildVariant());

				var mediumSides = sideGroup.ComboMealItems.Where(item => _settings.MediumSides.Any(side => side == item.MenuItemName)).ToList();
				var mediumDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Large)).ToList();
				variants.Add(_variantBuilder
						.BuildAlacarteItem(alacarteItem, TSConstants.MediumMeal, comboMeals.ComboMealId)
						.ConfigureCondiments(alacarteItem.Name, alacarteItem.ComboMealItems)
						.ConfigureSides(alacarteItem.Name, _settings.MediumSides, sideGroup)
						.ConfigureSideCondiments(alacarteItem.Name, sideGroup.ComboMealItems, TSConstants.Sides)
						.ConfigureDrinks(alacarteItem.Name, TSConstants.Large, drinkGroup)
						.AddModifierGroupsToVariant()
						.ConfigureGroupedVariantPrice(alacarteItem.ComboMealItems.FirstOrDefault() ?? new ComboMealItems(), priceInfo?.price ?? 0, TSConstants.Medium,
						mediumSides, mediumDrinks)
						.BuildVariant());

				var largeSides = sideGroup.ComboMealItems.Where(item => _settings.LargeSides.Any(side => side == item.MenuItemName)).ToList();
				var largeDrinks = drinkGroup.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList();
				variants.Add(_variantBuilder
						.BuildAlacarteItem(alacarteItem, TSConstants.LargeMeal, comboMeals.ComboMealId)
						.ConfigureCondiments(alacarteItem.Name, alacarteItem.ComboMealItems)
						.ConfigureSides(alacarteItem.Name, _settings.LargeSides, sideGroup)
						.ConfigureSideCondiments(alacarteItem.Name, sideGroup.ComboMealItems, TSConstants.Sides)
						.ConfigureDrinks(alacarteItem.Name, TSConstants.Medium, drinkGroup)
						.AddModifierGroupsToVariant()
						.ConfigureGroupedVariantPrice(alacarteItem.ComboMealItems.FirstOrDefault() ?? new ComboMealItems(), priceInfo?.price ?? 0, TSConstants.Large,
						largeSides, largeDrinks)
						.BuildVariant());
			}

			return variants;
		}
	}
}
