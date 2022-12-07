using Bolt;
using Bolt.Menu;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	internal class BoltMenuGenerator : MenuBase
	{
		private readonly OHEICSService service;
		BoltService _boltService;

		public BoltMenuGenerator(ILogger<BoltMenuGenerator> logger, OHEICSService service, BoltService boltService) : base(logger, service)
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
