namespace PoS.OHEICS.Store
{
	internal class StoreNameSearchRequest
	{
		public Session session { get; set; }
		public Request request { get; set; }

		public class Request
		{
			public int ChannelId { get; set; }
			public int RegionId { get; set; }
		}
	}
}
