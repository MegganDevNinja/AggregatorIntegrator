using CSharpFunctionalExtensions;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;

namespace Utilities.Services
{
	public interface ITSMenuBuilder
	{
		Task<Result<MenuResponse>> GetMenuFromTS(string locRef, string rvcRef);
		ITSMenuBuilder PopulateMenuSections(string rvcRef, bool noShakes);
		ITSMenuBuilder ConfigureBeverages();
		ITSMenuBuilder MapMenuItemsToMenuSections();
		ITSMenuBuilder PopulateBeverages();
		ITSMenuBuilder ConfigureDesserts(string rvcRef);
		ITSMenuBuilder PopulateShakes();
		ITSMenuBuilder PopulateComboMeals(string locRef, string rvcRef, bool isHalaal, bool noShakes);
		ITSMenuBuilder PopulateAlacarteItems(string rvcRef, bool isHalaal, bool noShakes);
		ITSMenuBuilder PopulateOutlierProducts(bool isHalaal, bool noShakes);
		//ITSMenuBuilder PopulateComboMealVariants(bool isHalaal, bool noShakes);
		bool IsMenuResponseValid();
		List<Section> BuildMenuSections();
		TSMenu Build();

	}
}
