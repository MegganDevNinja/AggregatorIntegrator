
namespace PoS.OHEICS.Configuration
{
	internal class GetLocalisationConfigurationsRequest
	{
		public Session session { get; set; } = default!;
		public RequestBody request { get; set; } = default!;

		public class RequestBody
		{
			public object Context { get; set; } = null;

			public int AddressCategory { get; set; }
			public int OrderClass { get; set; }
		}
	}
}
