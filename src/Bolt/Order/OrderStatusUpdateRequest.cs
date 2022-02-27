namespace Bolt.Order
{
    internal class OrderStatusUpdateRequest
    {
        public string provider_id { get; set; } = default!;
		public int order_id { get; set; }
    }
}
