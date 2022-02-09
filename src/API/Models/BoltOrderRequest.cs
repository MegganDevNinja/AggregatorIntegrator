namespace API.Models
{
    public class BoltOrderRequest
    {
        public string provider_id { get; set; }
        public int order_id { get; set; }
        public string order_reference_id { get; set; }
        public BoltPosOrderType order_type { get; set; }
        public BoltPosPaymentType payment_type { get; set; }
        public int created_ts { get; set; }
        public string created_datetime { get; set; }
        public int due_ts { get; set; }
        public string due_datetime { get; set; }
        public BoltUserInfo customer { get; set; }
        public BoltItem[] items { get; set; }
        public BoltPrice total_order_price { get; set; }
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
