namespace MrD.Notification
{
    internal class GetNotificationResponse
    {
        public int order_id { get; set; }
        public string store_id { get; set; }
        public string response_status { get; set; }
        public string response_description { get; set; }
    }
}
