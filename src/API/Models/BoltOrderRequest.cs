namespace API.Models
{
    public class BoltOrderRequest
    {

	    public string provider_id { get; set; } = default!;
		public int order_id { get; set; } = default!;
		public string order_reference_id { get; set; } = default!;
		public BoltPosOrderType order_type { get; set; } = default!;
		public BoltPosPaymentType payment_type { get; set; } = default!;
		public int created_ts { get; set; }
        public string created_datetime { get; set; } = default!;
		public int due_ts { get; set; }
        public string due_datetime { get; set; } = default!;
		public BoltUserInfo customer { get; set; } = default!;
		public BoltItem[] items { get; set; } = default!;
		public BoltPrice total_order_price { get; set; } = default!;
		public string? user_note { get; set; }
    }

    public enum BoltPosOrderType
    {
        delivery,
        pickup
    }

    public enum BoltPosPaymentType
    {
        cash,
        card_online
    }
}
