namespace Bolt.Order
{
    internal class RejectOrderRequest : OrderStatusUpdateRequest
    {
        public OrderRejectReason reject_reason { get; set; }
        public string? reject_comment { get; set; }
    }

    internal enum OrderRejectReason
    {
        do_not_wish_to_serve_this_client,
        too_many_orders,
        other
    }
}
