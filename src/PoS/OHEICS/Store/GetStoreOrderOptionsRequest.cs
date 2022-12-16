
using System;

namespace PoS.OHEICS.Configuration
{
	internal class GetStoreOrderOptionsRequest
	{
		public Session session { get; set; } = default!;
		public RequestBody request { get; set; } = default!;

		public class RequestBody
		{
			public object Context { get; set; } = null;
			public int OrderClass { get; set; }
			public DateTime OrderTime { get; set; }
			public bool SkipStoreSelection { get; set; }

			public int StoreId { get; set; }

			public bool UseStoreAddressLocalisationConfiguration { get; set; }

			public bool UseStoreLocalTime { get; set; }
		}
	}
}
