using PoS.TransactionServices.DTO;

namespace Utilities.Services
{
	public interface IMenuGeneratorBuilder
	{
		IMenuGeneratorBuilder InjectPopulatedMenu(TSMenu tsMenu);
		IMenuGeneratorBuilder GetSectionItems(Section section);
		IMenuGeneratorBuilder FormatSectionItems(Section section);
		ILookup<string, MealItem> BuildItems();
		IMenuGeneratorBuilder ConfigureShakes(bool noShakes);
		IMenuGeneratorBuilder ConfigureEspressoBeverages(string rvcRef);
		IMenuGeneratorBuilder ConfigurePromos();
		IMenuGeneratorBuilder ConfigureGroupedMeals();
		IMenuGeneratorBuilder ConfigureGroupedBeverages();
		TSMenu BuildMenu();

	}
}
