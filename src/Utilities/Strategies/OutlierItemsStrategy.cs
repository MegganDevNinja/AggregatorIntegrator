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
	public class OutlierItemsStrategy : IVariantListCreationStrategy
	{
		private readonly IUberVariantBuilder _variantBuilder;
		public OutlierItemsStrategy(IUberVariantBuilder uberVariantBuilder)
		{
			_variantBuilder = uberVariantBuilder;
		}
		public string Name => TSConstants.Outlier;

		public List<Variant> Create(ComboMeals1 comboMeal, Price_Info? priceInfo = default!)
		{
			var variants = new List<Variant>();

			foreach(var comboGroup in comboMeal.ComboGroups)
			{
				variants.Add(_variantBuilder
				.ConfigureOutlierItems(comboMeal, comboGroup)
				//.AddModifierGroupsToVariant()
				.BuildVariant());
			}

			return variants;
		}
	}
}
