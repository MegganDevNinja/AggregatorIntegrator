using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure.ResourceManager.Resources.Models;
using Humanizer;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Services;
using static Utilities.Enums;

namespace Utilities.Strategies
{
	public class StandaloneVariantStrategy : ISingleVariantCreationStrategy
	{
		private readonly IUberVariantBuilder _variantBuilder;
		public StandaloneVariantStrategy(IUberVariantBuilder builder)
		{
			_variantBuilder = builder;
		}

		public string Name => TSConstants.StandaloneMeal;

		public Variant Create(ComboMeals1 comboMeal, Price_Info priceInfo)
		{
			var variant = new Variant();

			_variantBuilder
				.CreateStandaloneMainItem(comboMeal, comboMeal.ComboGroups.FirstOrDefault(group => group.IsMainItem)?.ComboMealItems.ToList() ?? new List<ComboMealItems>())
				.ConfigureCondiments(comboMeal.Name, comboMeal.ComboGroups.FirstOrDefault(group => group.IsMainItem)?.ComboMealItems.ToList() ?? new List<ComboMealItems>());

			var isNotKingSizeCmb = comboMeal?.Tags?.Any(tag => tag.Contains(TSConstants.KingJrMeals) 
			|| tag.Contains(MenuSections.KingValueMeals.Humanize())
			|| tag.Contains(MenuSections.Favourites.Humanize())) ?? false;
			var comboGroups = isNotKingSizeCmb
				? comboMeal?.ComboGroups.Where(group => !group.IsMainGroup).ToList() ?? new List<ComboGroups>()
				: comboMeal?.ComboGroups ?? new List<ComboGroups>();


			foreach (var group in comboGroups)
			{
				_variantBuilder
					.ConfigureComboGroups(group.ComboMealItems.ToList(), group.Name, comboMeal.Name)
					.ConfigureSideCondiments(comboMeal.Name, group.ComboMealItems.ToList(), group.Name);	
			}

			variant = _variantBuilder
				.AddStandaloneModifierGroups(isNotKingSizeCmb)
				.ConfigureVariantPrice(comboMeal?.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.StandaloneMeal)
				.BuildVariant();

			return variant;
		}
	}
}
