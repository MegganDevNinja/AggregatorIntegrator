using PoS.TransactionServices.DTO;

namespace Utilities.Interfaces
{
	public interface IMenuGeneratorBuilder
	{
		IMenuGeneratorBuilder InjectPopulatedMenu(TSMenu tsMenu);
		IMenuGeneratorBuilder ConfigureEspressoBeverages(string rvcRef);
		IMenuGeneratorBuilder ConfigurePromos();
		TSMenu BuildMenu();

	}
}
