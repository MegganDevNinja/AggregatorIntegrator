using Bolt;
using Bolt.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	internal class BoltMenuGenerator : UtilitiesBase
	{
		BoltService _boltService;

		public BoltMenuGenerator(OHEICSService service, BoltService boltService) : base(service)
		{
			_boltService = boltService;
		}

		public async Task<BoltMenu> GenerateBoltMenu(string storeId, bool uploadMenu)
		{
			var symphonyProducts = await GetMenuForAggregator(storeId).ConfigureAwait(false);
			var boltMenu = GetBoltMenu(symphonyProducts, true);
			System.IO.File.WriteAllText("boltmenu.txt", JsonConvert.SerializeObject(boltMenu, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
			//if (uploadMenu)
			//	Console.WriteLine(await _boltService.UploadMenu(boltMenu).ConfigureAwait(false));
			return boltMenu;
		}

		private BoltMenu GetBoltMenu(List<Product> symphonyProducts, bool includeModifiers)
		{
			return new BoltMenu();
		}
	}
}
