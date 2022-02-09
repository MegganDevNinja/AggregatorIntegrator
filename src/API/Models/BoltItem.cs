namespace API.Models
{
    public class BoltItem
    {
        public string name { get; set; }
        public string sku { get; set; }
        public int qty { get; set; }
        public BoltPrice unit_item_price { get; set; }
        public BoltOption[] options { get; set; }
        public BoltPrice total_item_price { get; set; }
        public string? user_note { get; set; }
    }
}
