using CSharpFunctionalExtensions;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;

namespace Utilities.Interfaces
{
	public interface ITSMenuBuilder
	{
		Task<Result<MenuResponse>> GetMenuFromTS(string locRef, string rvcRef);
		ITSMenuBuilder PopulateMenuSections(string rvcRef, bool noShakes);
		ITSMenuBuilder PopulateComboMeals(string locRef, string rvcRef, bool isHalaal, bool noShakes);
		ITSMenuBuilder PopulateAlacarteItems(string rvcRef, bool isHalaal, bool noShakes);
		TSMenu Build();

	}
}
