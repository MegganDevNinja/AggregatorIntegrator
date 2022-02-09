namespace API.Models
{
    public class BoltCancelOrder
    {
        public string provider_id { get; set; }
        public int order_id { get; set; }
        public string order_reference_id { get; set; }
    }
}
