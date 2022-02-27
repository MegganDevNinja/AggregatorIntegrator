namespace MrD.Notification
{
    internal class UpdateNotificationResponse
    {
        public int order_id { get; set; }
        public string store_id { get; set; } = default!;
		public string response_status { get; set; } = default!;
		public string response_description { get; set; } = default!;
	}
}
