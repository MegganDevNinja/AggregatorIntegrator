namespace MrD.Notification
{
    internal class GetNotificationsResponse
    {
        public List[] list { get; set; } = default!;
		public int limit { get; set; }
        public int offset { get; set; }
        public int total { get; set; }

        public class List
        {
            public int order_id { get; set; }
            public string store_id { get; set; } = default!;
			public string response_status { get; set; } = default!;
			public string response_description { get; set; } = default!;
		}
    }
}
