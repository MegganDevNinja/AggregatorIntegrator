using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;

namespace Utilities.Services
{
	public interface ITSMenuBuilder
	{
		Task<Result<ITSMenuBuilder>> GetMenuFromTS(string locRef, string rvcRef);
		ITSMenuBuilder PopulateMenuSections(string rvcRef);
		ITSMenuBuilder MapMenuItemsToMenuSections();
		ITSMenuBuilder PopulateBeverages(string sectionTitle);
		ITSMenuBuilder PopulateDessert();
		ITSMenuBuilder PopulateShakes();
		ITSMenuBuilder PopulateComboMeals(Section section, bool isHalaal, bool noShakes);
		ITSMenuBuilder PopulateOutlierProducts(bool isHalaal);
		ITSMenuBuilder PopulateComboMealVariants(bool isHalaal, bool noShakes);
		bool IsMenuResponseValid();
		List<Section> BuildMenuSections();
		TSMenu Build();

	}
}
