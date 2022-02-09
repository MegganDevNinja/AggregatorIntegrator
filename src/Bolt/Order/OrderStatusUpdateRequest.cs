namespace Bolt.Order
{
    internal class OrderStatusUpdateRequest
    {
        public string provider_id { get; set; }
        public int order_id { get; set; }
    }
}
