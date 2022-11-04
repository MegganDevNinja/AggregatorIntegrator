using Bolt;
using Bolt.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	internal class BoltMenuGenerator : UtilitiesBase
	{
		private readonly OHEICSService service;
		BoltService _boltService;

		public BoltMenuGenerator(OHEICSService service, BoltService boltService) : base(service)
		{
			this.service = service;
			_boltService = boltService;
		}

		public async Task<BoltMenu> GenerateBoltMenu(string storeId, bool uploadMenu)
		{
			throw new NotImplementedException();
		}
	}
}
