using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Services;

namespace Utilities.Strategies
{
	public class AlaCarteVariantStrategy : ISingleVariantCreationStrategy
	{
		private readonly IUberVariantBuilder _variantBuilder;

		public string Name => TSConstants.Only;

		public AlaCarteVariantStrategy(IUberVariantBuilder builder)
		{
			_variantBuilder = builder;
		}

		public Variant Create(ComboMeals1 comboMeal, Price_Info priceInfo)
		{
			var group = comboMeal?.ComboGroups?.FirstOrDefault() ?? new ComboGroups();
			var comboItems = group.ComboMealItems?.ToList() ?? new List<ComboMealItems>();
			var name = group.Name ?? string.Empty;

			return _variantBuilder
				.BuildAlacarteItem(group, TSConstants.Only, comboMeal.ComboMealId)
				.ConfigureCondiments(name, comboItems)
				.AddModifierGroupsToVariant()
				.ConfigureVariantPrice(comboMeal.ComboGroups ?? new List<ComboGroups>(), priceInfo.price, TSConstants.Only)
				.BuildVariant();
		}
	}
}
